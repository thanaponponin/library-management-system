# Architecture

## 1. High-level system diagram

```mermaid
flowchart LR
    subgraph Client["Browser"]
        SPA["Angular 22 SPA<br/>(standalone components, signals)"]
    end

    subgraph Edge["Web tier (nginx / ng serve proxy)"]
        NGINX["Static files + reverse proxy<br/>/api → API"]
    end

    subgraph API["ASP.NET Core 10 Web API (Lms.Api)"]
        direction TB
        MW["Middleware pipeline<br/>Serilog request log → Exception handler (ProblemDetails)<br/>→ CORS → JWT authentication → Authorization → Rate limiter"]
        CTRL["Versioned REST controllers<br/>/api/v1/*  (Swagger / OpenAPI)"]
        MW --> CTRL
    end

    subgraph APP["Business layer (Lms.Application)"]
        SVC["Application services<br/>Auth · Books · Loans · Catalog · Users · Audit · Recommendations"]
        VAL["FluentValidation validators"]
        PORTS["Ports (interfaces)<br/>Repositories · UnitOfWork · ICurrentUser · ITokenService · IPasswordHasher"]
        CACHE[("IMemoryCache<br/>categories / shelves")]
        SVC --> VAL
        SVC --> PORTS
        SVC --> CACHE
    end

    subgraph DOMAIN["Domain (Lms.Domain)"]
        ENT["Entities & rules<br/>Book · Loan · User · Category · Shelf · AuditLog"]
    end

    subgraph INFRA["Data access layer (Lms.Infrastructure)"]
        REPO["EF Core repositories"]
        CTX["LmsDbContext<br/>(Unit of Work, audit trail, UTC timestamps,<br/>optimistic concurrency)"]
        SEC["JWT token service · PBKDF2 password hasher"]
        REPO --> CTX
    end

    DB[("SQL Server<br/>LibraryManagement")]
    LOGS[["Serilog sinks<br/>console + rolling JSON files"]]

    SPA -- "HTTPS JSON + Bearer JWT" --> NGINX --> MW
    CTRL --> SVC
    SVC --> ENT
    PORTS -. "implemented by" .-> REPO
    PORTS -. "implemented by" .-> SEC
    CTX --> DB
    API --> LOGS
```

### Dependency rule (Clean Architecture)

```mermaid
flowchart TB
    Api["Lms.Api<br/>(Presentation)"] --> Infrastructure["Lms.Infrastructure<br/>(Data access)"]
    Api --> Application
    Infrastructure --> Application["Lms.Application<br/>(Business)"]
    Application --> Domain["Lms.Domain<br/>(Entities, rules)"]
```

Arrows point toward the core. `Lms.Domain` references nothing; `Lms.Application` defines the
interfaces it needs (repositories, unit of work, current user, token service) and
`Lms.Infrastructure` implements them. Only `Lms.Api` (the composition root) knows every layer,
and it only uses Infrastructure to register services.

## 2. Request / data flow — borrowing a book

```mermaid
sequenceDiagram
    autonumber
    actor M as Member
    participant UI as Angular (BookDetailPage)
    participant I as HTTP interceptors
    participant C as LoansController
    participant S as LoanService
    participant D as Loan / Book (domain)
    participant R as Repositories + LmsDbContext
    participant DB as SQL Server

    M->>UI: Click "Borrow this book"
    UI->>I: POST /api/v1/loans { bookId }
    I->>C: adds Authorization Bearer token
    Note over C: JWT validated, fallback policy = authenticated user
    C->>S: BorrowAsync(request)
    S->>S: FluentValidation
    S->>R: load user, book, active-loan count, duplicate check
    S->>D: Loan.Create(...) → book.CheckOut()
    Note over D: Rules: copy available, ≤5 active loans,<br/>no duplicate copy, active account
    S->>R: Add(loan); SaveChangesAsync()
    R->>DB: BEGIN TRAN · INSERT Loan · UPDATE Book (WHERE ConcurrencyStamp = @old)<br/>INSERT AuditLogs · COMMIT
    DB-->>R: ok (or 0 rows → ConcurrencyException → 409)
    R-->>S: saved
    S-->>C: LoanDto
    C-->>UI: 201 Created
    UI-->>M: Toast "You borrowed …" and refreshed availability
```

Error path: any exception thrown in the layers below is translated once, in
`GlobalExceptionHandler`, into an RFC 9457 problem-details response
(`400` validation with per-field errors, `401`, `403`, `404`, `409` business rule / concurrency, `500`).
The Angular `errorInterceptor` turns that into an `ApiError`; forms map field errors back onto the
matching inputs and pages show the message.

## 3. Key architectural decisions

| # | Decision | Why | Trade-off |
|---|----------|-----|-----------|
| 1 | **Clean Architecture in 4 projects** (Domain, Application, Infrastructure, Api) implementing the required three tiers | Compiler-enforced dependency direction; business rules testable without a database or HTTP | More projects than a single-project 3-layer app |
| 2 | **Rich domain model** (`Book.CheckOut()`, `Loan.Create()`, `Loan.Return()`) | Availability and borrowing rules live in one place and cannot be bypassed by another service | Entities use private setters; EF needs private constructors |
| 3 | **Repository + Unit of Work** over EF Core (no CQRS/MediatR) | Keeps services free of EF, easy to mock; the domain is small enough that CQRS would add ceremony without benefit | Repositories expose purpose-built queries rather than `IQueryable` |
| 4 | **Optimistic concurrency** (`ConcurrencyStamp` on `Book`) + DB check constraint `AvailableCopies BETWEEN 0 AND TotalCopies` | Two people can never take the last copy; no locks held | The loser gets a `409` and retries |
| 5 | **Copies per title** (`TotalCopies` / `AvailableCopies`) | Real libraries hold several copies; "availability status" is derived (`Available` when any copy is in) | No per-copy barcode tracking (see assumptions) |
| 6 | **Soft delete of books** | "Remove from inventory" must not destroy the borrowing history; filtered unique index lets a removed ISBN be re-added | Queries must exclude deleted books (done in `BookRepository`) |
| 7 | **Automatic audit trail** in `LmsDbContext.SaveChangesAsync` | Every create/update/delete is recorded with who/when/what changed, in the same transaction, without services having to remember | Two inserts per save that changes data |
| 8 | **Stateless JWT** auth, role claim, policy `LibrarianOnly`, global fallback policy "authenticated" | Works for SPA and any API client; secure by default (new endpoints are protected unless marked `[AllowAnonymous]`) | Tokens cannot be revoked before expiry (2 h) |
| 9 | **ProblemDetails everywhere** via one `IExceptionHandler` | One consistent error contract; controllers contain no try/catch | — |
| 10 | **URL-segment API versioning** (`/api/v1`) + Swagger | Explicit, cache-friendly, easy to route | — |
| 11 | **In-memory caching** of categories and shelves (30 min, invalidated on change) | Read on every search screen, almost never change | Per-instance cache; switch `IMemoryCache` for Redis when scaling out |
| 12 | **Signals-based state** in Angular (`AuthStore`, `CatalogStore`, page-level signals) and URL as state for search filters | No extra state library; search results are shareable and survive refresh/back | Stores are hand-written services |
| 13 | **Same-origin deployment** (nginx / dev proxy forwards `/api`) | No CORS in production, API not exposed separately | Needs the proxy in dev (`proxy.conf.json`) |

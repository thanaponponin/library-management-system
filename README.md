# Library Management System

A full-stack library system for the *Senior Software Developer Technical Assessment*:
librarians manage the inventory, assign books and process returns; members search, borrow,
return and see their history. Every borrowing and return is kept as a transaction record, and
every data change is written to an audit log.

| Layer | Technology |
|-------|-----------|
| Presentation (UI) | **Angular 22** (standalone components, signals, reactive forms, lazy routes) |
| Presentation (API) | **ASP.NET Core 10 Web API**, JWT bearer auth, API versioning, Swagger/OpenAPI, Serilog |
| Business | `Lms.Application` services + `Lms.Domain` model, FluentValidation |
| Data access | **EF Core 10**, repositories + unit of work, **SQL Server** |
| Tests | xUnit + NSubstitute (unit), WebApplicationFactory + SQLite in-memory (integration), Vitest (Angular) |
| Delivery | Dockerfiles + `docker-compose`, GitHub Actions CI |

---

## Contents

1. [Quick start](#1-quick-start)
2. [Features](#2-features)
3. [Solution architecture](#3-solution-architecture)
4. [Technology stack and rationale](#4-technology-stack-and-rationale)
5. [Database](#5-database)
6. [API overview](#6-api-overview)
7. [Security and error handling](#7-security-and-error-handling)
8. [Testing](#8-testing)
9. [Assumptions and design decisions](#9-assumptions-and-design-decisions)
10. [Project structure](#10-project-structure)
11. [AI usage disclosure](#11-ai-usage-disclosure)

---

## 1. Quick start

### Option A: Docker (everything in containers)

Requires Docker Desktop.

```bash
docker compose up --build
```

| URL | What |
|-----|------|
| http://localhost:8080 | Angular app (nginx, proxies `/api` to the API) |
| http://localhost:5081/swagger | Swagger UI (API container; 5080 stays free for a locally run API) |
| `localhost,14333` | SQL Server (user `sa`, password from `SA_PASSWORD`, default in `docker-compose.yml`) |

The API applies the EF Core migrations and seeds demo data on first start.
Set `SA_PASSWORD` and `JWT_SIGNING_KEY` environment variables to override the demo secrets.

### Option B: Run locally (development)

Prerequisites: **.NET SDK 10**, **Node.js 22+ / npm**, and SQL Server (**LocalDB** works out of the box on Windows;
otherwise change `ConnectionStrings:LibraryDb` in `backend/src/Lms.Api/appsettings.json`).

```bash
# 1) API  ->  http://localhost:5080  (Swagger at /swagger)
cd backend
dotnet run --project src/Lms.Api --launch-profile http

# 2) Web  ->  http://localhost:4200  (dev server proxies /api to :5080)
cd frontend
npm install
npm start
```

On first start the API creates the `LibraryManagement` database, applies migrations and seeds
categories, shelves, 20 books, sample loans (including an overdue one) and these demo accounts:

| Role | Username | Password |
|------|----------|----------|
| Librarian | `librarian` | `Librarian@123` |
| Member | `member` | `Member@123` |
| Member | `jane` | `Member@123` |

> The development JWT signing key lives in `appsettings.Development.json`. In any other environment the
> API **refuses to start** without `Jwt:SigningKey` (≥ 32 chars), supplied by environment variable
> (`Jwt__SigningKey`) or a secret store.

To create the database by hand instead: `sqlcmd -S "(localdb)\MSSQLLocalDB" -i database/schema.sql`.

**Troubleshooting: `Cannot create file '...\LibraryManagement.mdf' because it already exists` (error 5170).**
The database files exist in your user folder but the LocalDB instance no longer has the database registered
(for example after the instance was recreated, or when the files were created by a different LocalDB instance).
Re-attach the existing files (keeps the data), then start the API again:

```bash
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "CREATE DATABASE [LibraryManagement] ON (FILENAME=N'%USERPROFILE%\LibraryManagement.mdf'), (FILENAME=N'%USERPROFILE%\LibraryManagement_log.ldf') FOR ATTACH"
```

If another SQL Server process still has the files open (`Operating system error 32`), stop that process first.

### Running the tests

```bash
cd backend  && dotnet test                 # 35 unit + 15 integration tests
cd frontend && npx ng test --watch=false    # Vitest
```

---

## 2. Features

### Functional requirements → implementation

| Requirement | Where |
|---|---|
| **Auth & RBAC**: Librarian and Member roles | JWT login/register (`/auth`), `LibrarianOnly` policy, global "must be signed in" fallback policy; Angular `authGuard` / `librarianGuard` and role-aware navigation |
| Librarian: manage inventory, add / update / delete books | `BooksController` POST/PUT/DELETE, Angular *Add book* / *Edit* / *Remove* |
| Librarian: assign books to users | `POST /loans/assign`, *Assign to a member* panel on the book page (member search with typeahead, custom loan period) |
| Librarian: process returns | `POST /loans/{id}/return` from the book page (current borrowers) or the *Transactions* page |
| Librarian: view borrowing & return history | *Transactions* page: filter by status (Borrowed / Overdue / Returned), text, date range, member, book |
| Member: search, view details, borrow, return, personal history | *Books*, book detail, *My loans* |
| **Book fields**: ISBN, title, author, publisher, year, category, shelf/location, availability | `Book` entity; ISBN-10/13 checksum validated on client and server |
| Create / update / remove / track availability / assign to shelves | `Book.CheckOut()/CheckIn()/SetTotalCopies()/Remove()`, shelf select; *Shelves & categories* page to add locations |
| **Search & filter** by title, author, ISBN, category, availability | `GET /books?search=&title=&author=&isbn=&categoryId=&status=` |
| *Bonus*: advanced filtering, sorting, pagination | publisher, shelf, year range; sort by title / author / year / availability / date added; server-side paging. Filters live in the URL (shareable, back button works) |
| **Borrowing**: assign, block unavailable, record date, current borrower | `Loan.Create()` rules (see below); `BorrowedAt`, `DueDate`; current borrowers on the book page |
| **Returning**: process, update availability, record date, keep history | `Loan.Return()`; loans are never deleted |
| **Transaction history**: user, book, borrow date, return date, status | `LoanDto` / `Loans` table |

### Business rules (enforced in the domain model)

- A book cannot be borrowed when no copy is available (`409 book_unavailable`).
- A member can hold at most **5** books at once and only **one copy** of the same title.
- Loan period: 14 days by default; librarians may choose 1–90 days when assigning.
- A loan is **Overdue** when it is not returned after its due date.
- Members can only return their own loans; librarians can return any.
- Total copies cannot be reduced below the number on loan; a book with copies on loan cannot be removed.
- Removing a book is a soft delete, so its borrowing history stays intact.
- Inactive accounts cannot sign in or borrow.

### Bonus items delivered

| Bonus | Implementation |
|---|---|
| Unit tests | 35 xUnit tests (domain rules, services with NSubstitute, validators, recommendation ranking) + Vitest specs for the Angular auth store, interceptors and ISBN validator |
| Integration tests | 15 tests that run the real API in memory (`WebApplicationFactory`) against SQLite: auth, RBAC, full borrow/return cycle, search/paging, validation, duplicates, soft delete + audit |
| Docker support | `backend/Dockerfile`, `frontend/Dockerfile` (nginx), `docker-compose.yml` with SQL Server and health check |
| CI/CD pipeline | `.github/workflows/ci.yml`: build + test backend (incl. "migrations up to date" check), build + test frontend, build Docker images |
| Clean Architecture | Domain / Application / Infrastructure / Api projects with inward-only dependencies |
| API versioning | `Asp.Versioning` URL segment: `/api/v1/...` |
| Swagger / OpenAPI | `/swagger`, with JWT "Authorize" button and XML doc comments |
| Caching strategy | `IMemoryCache` for categories and shelves (cache-aside, 30 min, invalidated on create); Angular `CatalogStore` loads reference data once per session; nginx caches hashed bundles for a year |
| Audit logging | Automatic, transactional audit trail of every insert/update/delete (who, when, changed fields), browsable on the *Audit log* page |
| AI-assisted feature | "Recommended for you": content-based recommender using the member's borrowing history (see §9) |

---

## 3. Solution architecture

The solution follows the required **three-tier architecture**, organised with **Clean Architecture**:

| Tier | Projects | Responsibility |
|---|---|---|
| **Presentation** | `frontend/` (Angular), `Lms.Api` | UI; HTTP endpoints, authentication, versioning, OpenAPI, error contract |
| **Business** | `Lms.Application`, `Lms.Domain` | Use cases, validation, authorization of resource ownership, business rules, DTO mapping |
| **Data access** | `Lms.Infrastructure` | EF Core `DbContext`, repositories, migrations, seeding, JWT and password hashing |

Diagrams (system components, layers, data flow, key decisions): **[docs/architecture.md](docs/architecture.md)**.

```mermaid
flowchart LR
    UI["Angular SPA"] -->|"JSON + JWT /api/v1"| API["Lms.Api<br/>controllers + middleware"]
    API --> APP["Lms.Application<br/>services, validators, ports"]
    APP --> DOM["Lms.Domain<br/>entities + rules"]
    INF["Lms.Infrastructure<br/>EF Core, repositories, JWT"] -. implements ports .-> APP
    INF --> DB[("SQL Server")]
```

How the principles show up in the code:

- **Separation of concerns**: controllers only translate HTTP ↔ service calls (one line each); services orchestrate; entities enforce rules; repositories own queries.
- **SOLID**: small single-purpose services (S); new recommendation engines or token providers plug in via interfaces (O, D); repositories are segregated per aggregate (I); all collaborators are interfaces injected by constructor (D).
- **Dependency Injection**: each layer exposes `AddApplication()` / `AddInfrastructure()`; `Program.cs` is the only composition root.
- **Exception handling**: services throw meaningful exceptions (`NotFoundException`, `ConflictException`, `ForbiddenException`, `DomainException`, `ValidationException`, `ConcurrencyException`); one `GlobalExceptionHandler` maps them to problem details.
- **Logging strategy**: Serilog, configured in `appsettings.json`; structured logs (named properties, not string concatenation) to console and daily-rolling compact JSON files (14 days). One summary line per HTTP request; `Information` for business events (book added, loan issued/returned, sign-in); `Warning` for expected failures (failed login, rule violation); `Error` with stack trace for unexpected exceptions. The client never sees internal details. Every error response carries a `traceId` to match it to the log.
- **Object mapping**: explicit mapping extension methods (`ToDto()`); see §9 for why no mapping library.

### Frontend architecture

```
src/app
├── core/          singletons: models (API contracts), typed API clients, AuthStore, CatalogStore,
│                  HTTP interceptors (token + error normalisation), route guards, toast/confirm services
├── shared/        presentational building blocks: pagination, status badge, field errors, validators, dialogs
├── layout/        application shell (responsive top bar / mobile menu)
└── features/      lazy-loaded pages: auth, books (list, detail, form), loans, admin (transactions, members,
                   shelves & categories, audit log)
```

- **State management**: Angular **signals**. Cross-page state lives in small injectable stores
  (`AuthStore`: session, role, persisted to `localStorage`, auto-logout at token expiry; `CatalogStore`: reference
  data loaded once). Page state is local signals; search filters are kept **in the URL** (query params are the
  source of truth). RxJS is used where streams matter (`switchMap` cancels stale searches, debounced typeahead).
- **Form validation**: reactive forms with validators that mirror the server rules (ISBN checksum, password
  strength, lengths, ranges); server-side `400` field errors are mapped back onto the matching controls.
- **Error handling**: `errorInterceptor` converts every failure into an `ApiError`; session expiry (401) signs the
  user out and returns to the login page; network/5xx/403/429 show a toast; pages show business errors inline.
- **Responsive design**: CSS grid/flex layout, collapsible navigation below 960 px, tables turn into stacked cards
  below 720 px; accessible labels, focus styles, skip link and `prefers-reduced-motion` support.
- **Intuitive navigation**: role-aware menu, breadcrumbs back links, deep-linkable pages, confirmation dialogs
  for destructive actions, toasts for outcomes.

---

## 4. Technology stack and rationale

| Choice | Rationale |
|---|---|
| **.NET 10 (LTS)** instead of .NET 8 | The brief prefers .NET 8. .NET 8 reached end of support in November 2026, so a new system today should start on the current LTS release, .NET 10 (supported to Nov 2028). The code uses nothing that is .NET 10-specific beyond C# 14 conveniences; retargeting to `net8.0` means changing `TargetFramework` in `Directory.Build.props` and the package versions in `Directory.Packages.props`. |
| **Angular 22** (allowed alternative to React) | Opinionated structure (DI, routing, forms, HTTP interceptors) that maps well onto an enterprise, layered backend; first-class TypeScript; signals give simple, explicit state management without an extra library. |
| **SQL Server + EF Core** | Preferred database; relational integrity (FKs, check constraints, filtered unique index) fits loans and inventory; migrations keep schema and code in sync. |
| **FluentValidation** | Validation rules as testable classes in the business layer, independent of HTTP. |
| **Serilog** | Structured logging with sinks configured in settings. |
| **Asp.Versioning + Swashbuckle** | Standard API versioning and OpenAPI tooling for ASP.NET Core. |
| **xUnit, NSubstitute, WebApplicationFactory, SQLite in-memory** | Fast, dependency-free tests; integration tests exercise the real pipeline (auth, validation, EF mappings, constraints). |
| **Central package management** (`Directory.Packages.props`) | One place to review and upgrade dependency versions; transitive security pins. |

---

## 5. Database

- **ERD and schema notes**: [database/ERD.md](database/ERD.md)
- **Creation script**: [database/schema.sql](database/schema.sql) (generated from the EF Core migration)
- **Migrations**: `backend/src/Lms.Infrastructure/Persistence/Migrations`

Tables: `Users`, `Categories`, `Shelves`, `Books`, `Loans`, `AuditLogs`.

```bash
# after changing the model
cd backend
dotnet tool restore
dotnet ef migrations add <Name> -p src/Lms.Infrastructure -s src/Lms.Api -o Persistence/Migrations
dotnet ef migrations script -p src/Lms.Infrastructure -s src/Lms.Api -o ../database/schema.sql
```

---

## 6. API overview

Base URL `/api/v1`. Full, interactive documentation at **`/swagger`**.

| Method | Path | Role | Purpose |
|---|---|---|---|
| POST | `/auth/register` | anonymous | Create member account (returns token) |
| POST | `/auth/login` | anonymous | Sign in (rate-limited) |
| GET | `/auth/me` | any | Current profile |
| GET | `/books` | any | Search / filter / sort / paginate |
| GET | `/books/{id}` | any | Details (+ current borrowers for librarians) |
| POST · PUT · DELETE | `/books`, `/books/{id}` | Librarian | Create / update / remove |
| GET · POST | `/categories`, `/shelves` | any · Librarian | Reference data |
| POST | `/loans` | any | Borrow for yourself |
| POST | `/loans/assign` | Librarian | Assign a book to a user |
| POST | `/loans/{id}/return` | owner or Librarian | Return |
| GET | `/loans/me` | any | My history |
| GET | `/loans` | Librarian | All transactions (filters) |
| GET | `/users` | Librarian | Members with active-loan counts |
| GET | `/audit-logs` | Librarian | Audit trail |
| GET | `/recommendations` | any | Personalised suggestions |
| GET | `/health` | anonymous | Health check |

Example error (business rule):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Business rule violation.",
  "status": 409,
  "detail": "'Dune' is not available for borrowing.",
  "code": "book_unavailable",
  "traceId": "0HNQS1JDS6017:00000001"
}
```

---

## 7. Security and error handling

- Passwords hashed with ASP.NET Core Identity's PBKDF2 hasher (salted, HMAC-SHA512, 100k iterations); never logged or audited.
- HMAC-SHA256 JWTs validated for issuer, audience, lifetime and signature; signing key validated at startup.
- **Secure by default**: a global authorization fallback policy requires authentication for every endpoint
  unless it explicitly opts out; librarian endpoints use a named policy. Resource ownership (e.g. returning
  someone else's loan) is checked in the business layer, not only in the UI.
- Login and registration are rate-limited per IP (10/min) against password guessing; login errors do not reveal
  whether the username exists.
- Input validated on both client and server; all SQL goes through EF Core parameters; user-supplied `LIKE`
  wildcards are escaped.
- Problem-details error contract; `500` responses never contain exception details.
- Optimistic concurrency + database check constraints protect inventory counts under concurrent requests.
- nginx sends `X-Content-Type-Options`, `X-Frame-Options` and `Referrer-Policy` headers.
- Token storage: the SPA keeps the JWT in `localStorage` for simplicity. For production, an httpOnly cookie
  (BFF pattern) or short-lived access tokens with refresh tokens would reduce XSS exposure.

---

## 8. Testing

| Suite | What it covers |
|---|---|
| `Lms.UnitTests/Domain` | Availability, copy counts, loan limit, duplicates, inactive users, returns, overdue logic, ISBN normalisation |
| `Lms.UnitTests/Application` | `LoanService` authorization and orchestration (mocked repositories), recommendation ranking and cold start, validators, seed data ISBNs |
| `Lms.IntegrationTests` | Real HTTP pipeline + EF Core on SQLite: login / register / 401 / 403, full borrow → blocked → return cycle, assignment, search + sort + paging, validation errors, duplicate ISBN, soft delete keeps history and is audited |
| `frontend/**/*.spec.ts` | AuthStore + interceptors (token attachment, problem-details mapping, sign-out on 401), ISBN validator |

---

## 9. Assumptions and design decisions

**Assumptions**

- A "book" is a title with one or more identical physical copies. Availability is per title
  (`AvailableCopies > 0`). Per-copy barcodes/conditions are out of scope.
- Self-registration creates **members** only. Librarian accounts are provisioned by an administrator (seeded here).
- Members may borrow for themselves ("Borrow books" in the brief); librarians may also assign to any member.
- Members may return their own books in the app (the brief lists "Return borrowed books" for end users); in a
  real library this could be limited to the desk by removing that permission.
- Due dates and overdue status are informational; fines, reservations and notifications are out of scope.
- One library branch; time is stored in UTC and shown in the browser's time zone.

**Design decisions** (more in [docs/architecture.md](docs/architecture.md#3-key-architectural-decisions))

- **No AutoMapper.** Mapping is a handful of explicit `ToDto()` extension methods: compile-time checked,
  easy to read and debug, and no runtime reflection or license concerns. A library would add little for this many DTOs.
- **No MediatR/CQRS.** Application services with clear interfaces are simpler for this domain; the read side
  already uses tailored, `AsNoTracking` queries.
- **Derived status values** (availability, overdue) are computed, not stored, so they can never be stale.
- **Soft delete** for books; loans are immutable history apart from the return.
- **Audit trail in the DbContext** so it cannot be forgotten by a new feature.
- **Recommendations ("AI-assisted")**: a content-based filtering engine (`ContentBasedRecommendationService`).
  It builds a taste profile from the user's history (authors weighted 3, categories 2, normalised by frequency),
  scores available unread books, breaks ties by popularity (0.5), explains each suggestion ("Because you borrowed
  books by …") and falls back to the most borrowed books for new users. It sits behind `IRecommendationService`, so an
  LLM- or embedding-based engine could replace it without touching the API or UI. A rule-based model was chosen
  deliberately: deterministic, explainable, testable, no external service or data sharing.

**Possible next steps**: refresh tokens / httpOnly cookie, reservations and waitlists, email reminders for due
dates, per-copy tracking, distributed cache (Redis) for multiple API instances, E2E tests (Playwright),
OpenTelemetry tracing.

---

## 10. Project structure

```
.
├── backend/
│   ├── Directory.Build.props / Directory.Packages.props   shared build settings, central package versions
│   ├── Lms.sln
│   ├── src/
│   │   ├── Lms.Domain/          Entities (Book, Loan, User, Category, Shelf, AuditLog), enums, DomainException
│   │   ├── Lms.Application/     Features/<Auth|Books|Loans|Catalog|Users|Audit|Recommendations>,
│   │   │                        Abstractions (ports), Common (exceptions, paging, validation)
│   │   ├── Lms.Infrastructure/  Persistence (DbContext, configurations, repositories, migrations, seed), Security
│   │   └── Lms.Api/             Controllers, exception handler, auth/versioning/Swagger setup, Program.cs
│   ├── tests/
│   │   ├── Lms.UnitTests/
│   │   └── Lms.IntegrationTests/
│   └── Dockerfile
├── frontend/                    Angular 22 app (see §3), Dockerfile, nginx.conf, proxy.conf.json
├── database/                    schema.sql, ERD.md
├── docs/                        architecture.md (diagrams + decisions)
├── docker-compose.yml
└── .github/workflows/ci.yml
```

---

## 11. AI usage disclosure

**Tool used:** Claude Code (Anthropic, model Claude Opus 5.5), an agentic coding assistant running in the Claude desktop app
with access to the project folder, a shell and a built-in browser.

**How it was used**

1. **Requirement analysis**: the assessment PDF was given to the assistant, which extracted the functional,
   technical and bonus requirements into a checklist (the table in §2).
2. **Scaffolding and implementation**: the assistant generated the solution structure (`dotnet new`, Angular CLI),
   and wrote the domain model, services, EF Core configuration, controllers, Angular pages, styles, tests,
   Docker/CI files and this documentation.
3. **Verification loop**: after each layer it built and ran things for real: `dotnet build`, `dotnet test`,
   `ng build`, `ng test`, the API against LocalDB with `curl` smoke tests, and the UI in a browser (login, search,
   borrow, return, assign, validation, role guard, mobile layout).
4. **Fixes driven by that feedback** (examples of where verification changed the code):
   - NuGet resolved .NET 11 packages that do not support `net10.0`; versions were pinned centrally and vulnerable
     transitive packages (`System.Security.Cryptography.Pkcs`, `Microsoft.Bcl.Cryptography`) were pinned to patched versions.
   - Smoke tests showed dates coming back from SQL Server without a `Z` suffix (`DateTimeKind.Unspecified`), which
     browsers would read as local time → added UTC value converters for all `DateTime` properties.
   - Audit JSON showed enums as numbers → serialised enums as strings.
   - Integration tests failed with "logger is already frozen" when two test hosts started → replaced Serilog's
     bootstrap logger with a plain startup logger.
   - Client-side form messages for unselected dropdowns read "Must be at least 1" → dedicated validator.

### 11.1 Prompts actually used (in order)

These are the real prompts from the session, kept short on purpose: the assessment PDF carried the detailed
requirements, so the prompts only had to set the goal and then react to what happened when the app was run.

| # | Prompt (original Thai → English) | What it produced |
|---|---|---|
| 1 | «เขียน code โครงงานตามเอกสารนี้โดย Frontend angular» + assessment PDF attached → *"Write the project code according to this document, with an Angular frontend."* | Requirement checklist, the whole backend, frontend, tests, database scripts, Docker/CI and documentation, each layer built and tested before the next. |
| 2 | Pasted the startup error `Cannot create file '...LibraryManagement.mdf' because it already exists` (error 5170) | Diagnosis (two LocalDB instances with the same name), database files re-attached without data loss, troubleshooting note added to §1. |
| 3 | «LocalDB ใช้ตัวไหน» → *"Which LocalDB instance is used?"* | Explanation of the instance, server name, file locations and connection string. |
| 4 | «ผมควรทำยังไง» → *"What should I do next?"* | Checklist before submission: try the app, review this section, test Docker, put the code in git. |
| 5 | Pasted `failed to connect to the docker API ... dockerDesktopLinuxEngine` | Docker Desktop started, API port in Docker moved to 5081 to avoid a clash with the local API, full stack verified at http://localhost:8080. |
| 6 | «แต่งวิธีการ prompt เพื่อสร้าง application ลงใน README ด้วย» → *"Also write the prompting approach used to build the application into the README."* | This section. |

### 11.2 Prompting approach

- **Give the source document, not a paraphrase.** Attaching the PDF kept every requirement (fields, roles, bonus
  items, deliverables) in front of the assistant; the first step it took was to turn the PDF into the feature checklist in §2,
  which was then used to check completeness at the end.
- **State the one hard constraint up front.** The only constraint added to the document was "Angular frontend";
  everything else (stack choices, architecture) was left to the document's own preferences and justified in §4 and §9.
- **Ask for working software, not code.** The assistant was expected to build, test and run every layer, so the
  prompts did not have to ask for tests or fixes separately; failures found while running were fixed in the same loop
  (see "Fixes driven by that feedback" above).
- **Paste the real error.** Follow-up prompts were the raw console output (prompts 2 and 5) instead of a description
  of it, so the diagnosis started from the exact error number and stack trace.
- **Ask short questions when something is unclear** (prompts 3 and 4) instead of guessing, and keep the answers
  in the README when they would help a reviewer too.

### 11.3 Reusable prompt sequence

To rebuild a project like this one step at a time (for example with a different assistant, or to review each layer
before moving on), the single prompt above can be split into these prompts. This is a template derived from how the
work was actually ordered, not a transcript.

1. *"Read the attached assessment. List every functional, technical and bonus requirement as a checklist, and note
   anything ambiguous with the assumption you will make."*
2. *"Propose the solution structure: Clean Architecture with .NET (Domain, Application, Infrastructure, Api), Angular
   frontend, SQL Server. Explain each technology choice against the document's stated preferences."*
3. *"Write the domain model with the borrowing rules inside the entities (availability, loan limit, no duplicate loan,
   overdue). Add unit tests for every rule and run them."*
4. *"Add the application services, validation, EF Core persistence with a migration, JWT authentication with
   Librarian/Member roles, and the REST API with versioning and Swagger. Run the API against LocalDB and smoke-test every
   endpoint, including 400/401/403/404/409 cases."*
5. *"Build the Angular frontend: login/register, book search with filters, sorting and pagination kept in the URL, book
   detail with borrow/return, librarian pages for books, loans, members, catalog and audit log. Responsive layout,
   form validation that also shows server errors. Test it in a browser as both roles."*
6. *"Add integration tests, Dockerfiles, docker-compose, a GitHub Actions workflow, the database script and ERD, and an
   architecture diagram. Run everything."*
7. *"Write the README: setup, architecture overview, stack rationale, assumptions and decisions, and an honest AI usage
   disclosure."*

**Ownership of decisions**: the architectural choices (Clean Architecture split, rich domain model, copies per
title, soft delete, DbContext-level audit, optimistic concurrency, explicit mapping, signals for state,
.NET 10 instead of an out-of-support .NET 8) are documented with their trade-offs above and in
`docs/architecture.md` so they can be reviewed and defended independently of how the code was produced.
All generated code was compiled, tested and exercised end to end before submission.

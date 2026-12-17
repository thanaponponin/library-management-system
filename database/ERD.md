# Database schema & ERD

Database: **Microsoft SQL Server** (`LibraryManagement`). The schema is owned by EF Core migrations
(`backend/src/Lms.Infrastructure/Persistence/Migrations`); [`schema.sql`](schema.sql) is the
equivalent creation script generated from them.

```mermaid
erDiagram
    Users ||--o{ Loans : "borrows (UserId)"
    Users ||--o{ Loans : "issues (IssuedById)"
    Users |o--o{ Loans : "processes return (ReturnProcessedById)"
    Books ||--o{ Loans : "is lent in"
    Categories ||--o{ Books : classifies
    Shelves ||--o{ Books : "stores"

    Users {
        int Id PK
        nvarchar(50) Username UK
        nvarchar(256) Email UK
        nvarchar(150) FullName
        nvarchar(500) PasswordHash "PBKDF2 (ASP.NET Core Identity v3)"
        nvarchar(20) Role "Member | Librarian"
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt "nullable"
    }

    Categories {
        int Id PK
        nvarchar(100) Name UK
        nvarchar(500) Description "nullable"
        datetime2 CreatedAt
        datetime2 UpdatedAt "nullable"
    }

    Shelves {
        int Id PK
        nvarchar(20) Code UK "e.g. A-01"
        nvarchar(200) Location "e.g. Floor 1 · Zone A"
        nvarchar(500) Description "nullable"
        datetime2 CreatedAt
        datetime2 UpdatedAt "nullable"
    }

    Books {
        int Id PK
        varchar(13) Isbn "UK where IsDeleted = 0"
        nvarchar(300) Title
        nvarchar(200) Author
        nvarchar(200) Publisher
        int PublicationYear
        nvarchar(2000) Description "nullable"
        int CategoryId FK
        int ShelfId FK
        int TotalCopies "CHECK >= 1"
        int AvailableCopies "CHECK 0..TotalCopies"
        bit IsDeleted "soft delete"
        uniqueidentifier ConcurrencyStamp "optimistic concurrency"
        datetime2 CreatedAt
        datetime2 UpdatedAt "nullable"
    }

    Loans {
        int Id PK
        int BookId FK
        int UserId FK "borrower"
        int IssuedById FK "who recorded the loan"
        int ReturnProcessedById FK "nullable"
        datetime2 BorrowedAt
        datetime2 DueDate
        datetime2 ReturnedAt "nullable, CHECK >= BorrowedAt"
        nvarchar(20) Status "Borrowed | Returned"
        datetime2 CreatedAt
        datetime2 UpdatedAt "nullable"
    }

    AuditLogs {
        bigint Id PK
        datetime2 Timestamp
        int UserId "nullable (system)"
        nvarchar(50) Username
        nvarchar(20) Action "Created | Updated | Deleted"
        nvarchar(100) EntityType
        nvarchar(50) EntityId
        nvarchar(max) Changes "JSON of changed fields"
    }
```

## Notes

- **Availability status** is derived, not stored: `Available` when `AvailableCopies > 0`, else `Unavailable`.
- **Overdue** is derived: `Status = 'Borrowed' AND DueDate < now`. Storing it would require a scheduled job to keep it correct.
- **Transaction history** = the `Loans` table. Rows are never deleted; returning a loan sets `ReturnedAt`, `Status` and `ReturnProcessedById`. With the joins to `Users` and `Books` this gives user info, book info, borrow date, return date and status.
- **Referential integrity**: all foreign keys are `ON DELETE NO ACTION`; books are soft-deleted so loans never lose their book.
- **Indexes** support the main queries: `Loans(UserId, Status)` (active loans per member, limit check), `Loans(BookId, Status)` (current borrowers), `Loans(BorrowedAt)` (history sort), `Books(Title)`, `Books(Author)`, `Books(CategoryId, AvailableCopies)` (category + availability filter), `AuditLogs(EntityType, EntityId)`.
- All timestamps are UTC.
- `AuditLogs` has no foreign key to `Users` on purpose: the audit trail must outlive any change to the data it describes.

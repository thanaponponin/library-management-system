/* =====================================================================
   Library Management System - database creation script (SQL Server)
   Generated from the EF Core migrations in
   backend/src/Lms.Infrastructure/Persistence/Migrations, so it always matches
   the code. The API also applies these migrations itself on startup.

   Usage:  sqlcmd -S "(localdb)\MSSQLLocalDB" -i database/schema.sql
   Seed data (demo users and books) is inserted by the API on first start.
   ===================================================================== */
IF DB_ID(N'LibraryManagement') IS NULL
    CREATE DATABASE [LibraryManagement];
GO
USE [LibraryManagement];
GO
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [AuditLogs] (
    [Id] bigint NOT NULL IDENTITY,
    [Timestamp] datetime2 NOT NULL,
    [UserId] int NULL,
    [Username] nvarchar(50) NULL,
    [Action] nvarchar(20) NOT NULL,
    [EntityType] nvarchar(100) NOT NULL,
    [EntityId] nvarchar(50) NOT NULL,
    [Changes] nvarchar(max) NULL,
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
);

CREATE TABLE [Categories] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
);

CREATE TABLE [Shelves] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(20) NOT NULL,
    [Location] nvarchar(200) NOT NULL,
    [Description] nvarchar(500) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_Shelves] PRIMARY KEY ([Id])
);

CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Username] nvarchar(50) NOT NULL,
    [Email] nvarchar(256) NOT NULL,
    [FullName] nvarchar(150) NOT NULL,
    [PasswordHash] nvarchar(500) NOT NULL,
    [Role] nvarchar(20) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
);

CREATE TABLE [Books] (
    [Id] int NOT NULL IDENTITY,
    [Isbn] varchar(13) NOT NULL,
    [Title] nvarchar(300) NOT NULL,
    [Author] nvarchar(200) NOT NULL,
    [Publisher] nvarchar(200) NOT NULL,
    [PublicationYear] int NOT NULL,
    [Description] nvarchar(2000) NULL,
    [CategoryId] int NOT NULL,
    [ShelfId] int NOT NULL,
    [TotalCopies] int NOT NULL,
    [AvailableCopies] int NOT NULL,
    [IsDeleted] bit NOT NULL,
    [ConcurrencyStamp] uniqueidentifier NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_Books] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Books_Copies] CHECK ([AvailableCopies] >= 0 AND [AvailableCopies] <= [TotalCopies]),
    CONSTRAINT [CK_Books_TotalCopies] CHECK ([TotalCopies] >= 1),
    CONSTRAINT [FK_Books_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Books_Shelves_ShelfId] FOREIGN KEY ([ShelfId]) REFERENCES [Shelves] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Loans] (
    [Id] int NOT NULL IDENTITY,
    [BookId] int NOT NULL,
    [UserId] int NOT NULL,
    [IssuedById] int NOT NULL,
    [ReturnProcessedById] int NULL,
    [BorrowedAt] datetime2 NOT NULL,
    [DueDate] datetime2 NOT NULL,
    [ReturnedAt] datetime2 NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_Loans] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Loans_ReturnAfterBorrow] CHECK ([ReturnedAt] IS NULL OR [ReturnedAt] >= [BorrowedAt]),
    CONSTRAINT [FK_Loans_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Loans_Users_IssuedById] FOREIGN KEY ([IssuedById]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Loans_Users_ReturnProcessedById] FOREIGN KEY ([ReturnProcessedById]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Loans_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);

CREATE INDEX [IX_AuditLogs_EntityType_EntityId] ON [AuditLogs] ([EntityType], [EntityId]);

CREATE INDEX [IX_AuditLogs_Timestamp] ON [AuditLogs] ([Timestamp]);

CREATE INDEX [IX_Books_Author] ON [Books] ([Author]);

CREATE INDEX [IX_Books_CategoryId_AvailableCopies] ON [Books] ([CategoryId], [AvailableCopies]);

CREATE UNIQUE INDEX [IX_Books_Isbn] ON [Books] ([Isbn]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_Books_ShelfId] ON [Books] ([ShelfId]);

CREATE INDEX [IX_Books_Title] ON [Books] ([Title]);

CREATE UNIQUE INDEX [IX_Categories_Name] ON [Categories] ([Name]);

CREATE INDEX [IX_Loans_BookId_Status] ON [Loans] ([BookId], [Status]);

CREATE INDEX [IX_Loans_BorrowedAt] ON [Loans] ([BorrowedAt]);

CREATE INDEX [IX_Loans_IssuedById] ON [Loans] ([IssuedById]);

CREATE INDEX [IX_Loans_ReturnProcessedById] ON [Loans] ([ReturnProcessedById]);

CREATE INDEX [IX_Loans_UserId_Status] ON [Loans] ([UserId], [Status]);

CREATE UNIQUE INDEX [IX_Shelves_Code] ON [Shelves] ([Code]);

CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);

CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261217070935_InitialCreate', N'10.0.16');

COMMIT;
GO



using Lms.Application.Abstractions.Security;
using Lms.Domain.Entities;
using Lms.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Lms.Infrastructure.Persistence.Seed;

public interface IDbInitializer
{
    Task InitializeAsync(bool seedSampleData, CancellationToken ct = default);
}

/// <summary>Applies migrations (SQL Server) or creates the schema (other providers, e.g. tests) and seeds demo data.</summary>
internal sealed class DbInitializer(LmsDbContext db, IPasswordHasher hasher, TimeProvider clock, ILogger<DbInitializer> logger)
    : IDbInitializer
{
    public async Task InitializeAsync(bool seedSampleData, CancellationToken ct = default)
    {
        if (db.Database.IsSqlServer())
        {
            logger.LogInformation("Applying database migrations");
            await db.Database.MigrateAsync(ct);
        }
        else
        {
            await db.Database.EnsureCreatedAsync(ct);
        }

        if (!seedSampleData || await db.Users.AnyAsync(ct)) return;

        logger.LogInformation("Seeding sample data");
        var categories = SeedData.Categories.Select(c => new Category(c.Name, c.Description)).ToList();
        var shelves = SeedData.Shelves.Select(s => new Shelf(s.Code, s.Location, s.Description)).ToList();
        db.Categories.AddRange(categories);
        db.Shelves.AddRange(shelves);

        var users = SeedData.Users.Select(u =>
        {
            var user = new User(u.Username, u.Email, u.FullName, u.Role);
            user.SetPasswordHash(hasher.Hash(user, u.Password));
            return user;
        }).ToList();
        db.Users.AddRange(users);
        await db.SaveChangesAsync(ct);

        var books = SeedData.Books.Select(b => new Book(b.Isbn, b.Title, b.Author, b.Publisher, b.Year,
            categories.Single(c => c.Name == b.Category).Id, shelves.Single(s => s.Code == b.Shelf).Id, b.Copies,
            b.Description)).ToList();
        db.Books.AddRange(books);
        await db.SaveChangesAsync(ct);

        // A little borrowing history so the dashboards and recommendations have something to show.
        var librarian = users.First(u => u.Role == UserRole.Librarian);
        var member = users.Single(u => u.Username == "member");
        var jane = users.Single(u => u.Username == "jane");
        var now = clock.GetUtcNow().UtcDateTime;

        var past = Loan.Create(books[0], member, librarian, now.AddDays(-40), 0, false);
        past.Return(librarian, now.AddDays(-30));
        var current = Loan.Create(books[1], member, member, now.AddDays(-3), 0, false);
        var overdue = Loan.Create(books[6], jane, librarian, now.AddDays(-20), 0, false);
        var janePast = Loan.Create(books[0], jane, jane, now.AddDays(-60), 1, false);
        janePast.Return(jane, now.AddDays(-50));
        db.Loans.AddRange(past, current, overdue, janePast);
        await db.SaveChangesAsync(ct);
    }
}

using Lms.Application.Abstractions.Persistence;
using Lms.Application.Common.Models;
using Lms.Application.Features.Audit;
using Lms.Application.Features.Users;
using Lms.Domain.Entities;
using Lms.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using static Lms.Infrastructure.Persistence.Repositories.QueryExtensions;

namespace Lms.Infrastructure.Persistence.Repositories;

internal sealed class CategoryRepository(LmsDbContext db) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default) =>
        await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) => db.Categories.AnyAsync(c => c.Id == id, ct);

    public Task<bool> NameExistsAsync(string name, CancellationToken ct = default) =>
        db.Categories.AnyAsync(c => c.Name == name, ct);

    public void Add(Category category) => db.Categories.Add(category);
}

internal sealed class ShelfRepository(LmsDbContext db) : IShelfRepository
{
    public async Task<IReadOnlyList<Shelf>> GetAllAsync(CancellationToken ct = default) =>
        await db.Shelves.AsNoTracking().OrderBy(s => s.Code).ToListAsync(ct);

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) => db.Shelves.AnyAsync(s => s.Id == id, ct);

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default) =>
        db.Shelves.AnyAsync(s => s.Code == code, ct);

    public void Add(Shelf shelf) => db.Shelves.Add(shelf);
}

internal sealed class UserRepository(LmsDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct = default)
    {
        var login = usernameOrEmail.Trim();
        var email = login.ToLowerInvariant();
        return db.Users.FirstOrDefaultAsync(u => u.Username == login || u.Email == email, ct);
    }

    public Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.Username == username.Trim(), ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.Email == email.Trim().ToLowerInvariant(), ct);

    public Task<PagedResult<UserWithStats>> SearchAsync(UserSearchQuery q, CancellationToken ct = default)
    {
        var query = db.Users.AsNoTracking();
        if (q.Role is { } role) query = query.Where(u => u.Role == role);
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var pattern = ContainsPattern(q.Search);
            var esc = LikeEscape.ToString();
            query = query.Where(u => EF.Functions.Like(u.FullName, pattern, esc)
                                     || EF.Functions.Like(u.Username, pattern, esc)
                                     || EF.Functions.Like(u.Email, pattern, esc));
        }

        return query.OrderBy(u => u.FullName).ThenBy(u => u.Id)
            .Select(u => new UserWithStats(u, u.Loans.Count(l => l.Status == LoanStatus.Borrowed)))
            .ToPagedResultAsync(q.Page, q.PageSize, ct);
    }

    public void Add(User user) => db.Users.Add(user);
}

internal sealed class AuditLogRepository(LmsDbContext db) : IAuditLogRepository
{
    public Task<PagedResult<AuditLog>> SearchAsync(AuditLogQuery q, CancellationToken ct = default)
    {
        var query = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.EntityType)) query = query.Where(a => a.EntityType == q.EntityType);
        if (!string.IsNullOrWhiteSpace(q.EntityId)) query = query.Where(a => a.EntityId == q.EntityId);
        if (q.UserId is { } userId) query = query.Where(a => a.UserId == userId);
        return query.OrderByDescending(a => a.Id).ToPagedResultAsync(q.Page, q.PageSize, ct);
    }
}

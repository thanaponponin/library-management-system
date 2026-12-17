using Lms.Application.Abstractions.Persistence;
using Lms.Application.Common.Models;
using Lms.Application.Features.Loans;
using Lms.Domain.Entities;
using Lms.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using static Lms.Infrastructure.Persistence.Repositories.QueryExtensions;

namespace Lms.Infrastructure.Persistence.Repositories;

internal sealed class LoanRepository(LmsDbContext db) : ILoanRepository
{
    private IQueryable<Loan> WithDetails => db.Loans
        .Include(l => l.Book)
        .Include(l => l.User)
        .Include(l => l.IssuedBy)
        .Include(l => l.ReturnProcessedBy);

    public Task<Loan?> GetByIdAsync(int id, CancellationToken ct = default) =>
        WithDetails.FirstOrDefaultAsync(l => l.Id == id, ct);

    public Task<int> CountActiveByUserAsync(int userId, CancellationToken ct = default) =>
        db.Loans.CountAsync(l => l.UserId == userId && l.Status == LoanStatus.Borrowed, ct);

    public Task<bool> HasActiveLoanAsync(int userId, int bookId, CancellationToken ct = default) =>
        db.Loans.AnyAsync(l => l.UserId == userId && l.BookId == bookId && l.Status == LoanStatus.Borrowed, ct);

    public async Task<IReadOnlyList<Loan>> GetActiveByBookAsync(int bookId, CancellationToken ct = default) =>
        await db.Loans.AsNoTracking().Include(l => l.User)
            .Where(l => l.BookId == bookId && l.Status == LoanStatus.Borrowed)
            .OrderBy(l => l.DueDate)
            .ToListAsync(ct);

    public Task<PagedResult<Loan>> SearchAsync(LoanSearchQuery q, DateTime now, CancellationToken ct = default)
    {
        var query = WithDetails.AsNoTracking();

        if (q.UserId is { } userId) query = query.Where(l => l.UserId == userId);
        if (q.BookId is { } bookId) query = query.Where(l => l.BookId == bookId);
        if (q.BorrowedFrom is { } from) query = query.Where(l => l.BorrowedAt >= from);
        if (q.BorrowedTo is { } to) query = query.Where(l => l.BorrowedAt < to.Date.AddDays(1));
        query = q.Status switch
        {
            LoanState.Returned => query.Where(l => l.Status == LoanStatus.Returned),
            LoanState.Overdue => query.Where(l => l.Status == LoanStatus.Borrowed && l.DueDate < now),
            LoanState.Borrowed => query.Where(l => l.Status == LoanStatus.Borrowed && l.DueDate >= now),
            _ => query,
        };
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var pattern = ContainsPattern(q.Search);
            var esc = LikeEscape.ToString();
            query = query.Where(l => EF.Functions.Like(l.Book!.Title, pattern, esc)
                                     || EF.Functions.Like(l.Book.Isbn, pattern, esc)
                                     || EF.Functions.Like(l.User!.FullName, pattern, esc)
                                     || EF.Functions.Like(l.User.Username, pattern, esc));
        }

        query = q.SortDirection == SortDirection.Asc
            ? query.OrderBy(l => l.BorrowedAt).ThenBy(l => l.Id)
            : query.OrderByDescending(l => l.BorrowedAt).ThenByDescending(l => l.Id);

        return query.ToPagedResultAsync(q.Page, q.PageSize, ct);
    }

    public async Task<IReadOnlyList<Book>> GetBooksBorrowedByUserAsync(int userId, CancellationToken ct = default) =>
        await db.Books.AsNoTracking().Include(b => b.Category)
            .Where(b => b.Loans.Any(l => l.UserId == userId))
            .ToListAsync(ct);

    public void Add(Loan loan) => db.Loans.Add(loan);
}

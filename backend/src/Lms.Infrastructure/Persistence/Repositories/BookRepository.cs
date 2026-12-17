using Lms.Application.Abstractions.Persistence;
using Lms.Application.Common.Models;
using Lms.Application.Features.Books;
using Lms.Domain.Entities;
using Lms.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using static Lms.Infrastructure.Persistence.Repositories.QueryExtensions;

namespace Lms.Infrastructure.Persistence.Repositories;

internal sealed class BookRepository(LmsDbContext db) : IBookRepository
{
    /// <summary>Books still in the inventory (removed books are soft-deleted).</summary>
    private IQueryable<Book> InInventory => db.Books.Where(b => !b.IsDeleted);

    private IQueryable<Book> WithReferences => InInventory.Include(b => b.Category).Include(b => b.Shelf);

    public Task<Book?> GetByIdAsync(int id, CancellationToken ct = default) =>
        WithReferences.FirstOrDefaultAsync(b => b.Id == id, ct);

    public Task<bool> IsbnExistsAsync(string isbn, int? excludeBookId = null, CancellationToken ct = default) =>
        InInventory.AnyAsync(b => b.Isbn == isbn && (excludeBookId == null || b.Id != excludeBookId), ct);

    public Task<PagedResult<Book>> SearchAsync(BookSearchQuery q, CancellationToken ct = default)
    {
        var query = WithReferences.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var pattern = ContainsPattern(q.Search);
            var isbn = Book.NormalizeIsbn(q.Search);
            query = query.Where(b => EF.Functions.Like(b.Title, pattern, LikeEscape.ToString())
                                     || EF.Functions.Like(b.Author, pattern, LikeEscape.ToString())
                                     || (isbn.Length >= 3 && b.Isbn.Contains(isbn)));
        }
        if (!string.IsNullOrWhiteSpace(q.Title))
            query = query.Where(b => EF.Functions.Like(b.Title, ContainsPattern(q.Title), LikeEscape.ToString()));
        if (!string.IsNullOrWhiteSpace(q.Author))
            query = query.Where(b => EF.Functions.Like(b.Author, ContainsPattern(q.Author), LikeEscape.ToString()));
        if (!string.IsNullOrWhiteSpace(q.Publisher))
            query = query.Where(b => EF.Functions.Like(b.Publisher, ContainsPattern(q.Publisher), LikeEscape.ToString()));
        if (!string.IsNullOrWhiteSpace(q.Isbn))
        {
            var isbn = Book.NormalizeIsbn(q.Isbn);
            query = query.Where(b => b.Isbn.Contains(isbn));
        }
        if (q.CategoryId is { } categoryId) query = query.Where(b => b.CategoryId == categoryId);
        if (q.ShelfId is { } shelfId) query = query.Where(b => b.ShelfId == shelfId);
        if (q.YearFrom is { } from) query = query.Where(b => b.PublicationYear >= from);
        if (q.YearTo is { } to) query = query.Where(b => b.PublicationYear <= to);
        query = q.Status switch
        {
            AvailabilityStatus.Available => query.Where(b => b.AvailableCopies > 0),
            AvailabilityStatus.Unavailable => query.Where(b => b.AvailableCopies == 0),
            _ => query,
        };

        var asc = q.SortDirection == SortDirection.Asc;
        query = q.SortBy switch
        {
            BookSortField.Author => asc ? query.OrderBy(b => b.Author).ThenBy(b => b.Title)
                                        : query.OrderByDescending(b => b.Author).ThenBy(b => b.Title),
            BookSortField.PublicationYear => asc ? query.OrderBy(b => b.PublicationYear).ThenBy(b => b.Title)
                                                 : query.OrderByDescending(b => b.PublicationYear).ThenBy(b => b.Title),
            BookSortField.CreatedAt => asc ? query.OrderBy(b => b.CreatedAt).ThenBy(b => b.Id)
                                           : query.OrderByDescending(b => b.CreatedAt).ThenByDescending(b => b.Id),
            BookSortField.Availability => asc ? query.OrderBy(b => b.AvailableCopies).ThenBy(b => b.Title)
                                              : query.OrderByDescending(b => b.AvailableCopies).ThenBy(b => b.Title),
            _ => asc ? query.OrderBy(b => b.Title).ThenBy(b => b.Id)
                     : query.OrderByDescending(b => b.Title).ThenBy(b => b.Id),
        };

        return query.ToPagedResultAsync(q.Page, q.PageSize, ct);
    }

    public async Task<IReadOnlyList<Book>> GetRecommendationCandidatesAsync(IReadOnlyCollection<int> excludeBookIds,
        IReadOnlyCollection<int> categoryIds, IReadOnlyCollection<string> authors, int take, CancellationToken ct = default) =>
        await WithReferences.AsNoTracking()
            .Where(b => b.AvailableCopies > 0 && !excludeBookIds.Contains(b.Id)
                        && (categoryIds.Contains(b.CategoryId) || authors.Contains(b.Author)))
            .OrderBy(b => b.Title)
            .Take(take)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Book>> GetMostBorrowedAvailableAsync(IReadOnlyCollection<int> excludeBookIds, int take,
        CancellationToken ct = default) =>
        await WithReferences.AsNoTracking()
            .Where(b => b.AvailableCopies > 0 && !excludeBookIds.Contains(b.Id))
            .OrderByDescending(b => b.Loans.Count)
            .ThenBy(b => b.Title)
            .Take(take)
            .ToListAsync(ct);

    public async Task<IReadOnlyDictionary<int, int>> GetBorrowCountsAsync(IReadOnlyCollection<int> bookIds,
        CancellationToken ct = default) =>
        await db.Loans.Where(l => bookIds.Contains(l.BookId))
            .GroupBy(l => l.BookId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public void Add(Book book) => db.Books.Add(book);
}

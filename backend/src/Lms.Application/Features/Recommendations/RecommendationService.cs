using Lms.Application.Abstractions.Persistence;
using Lms.Application.Abstractions.Security;
using Lms.Application.Features.Books;
using Lms.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Lms.Application.Features.Recommendations;

public sealed record RecommendationDto(BookDto Book, double Score, string Reason);

/// <summary>
/// Suggests books for the signed-in user. The default engine is a content-based recommender;
/// the interface allows an LLM- or embedding-based engine to be plugged in without touching callers.
/// </summary>
public interface IRecommendationService
{
    Task<IReadOnlyList<RecommendationDto>> GetForCurrentUserAsync(int take = 6, CancellationToken ct = default);
}

/// <summary>
/// Content-based filtering: builds a taste profile from the user's borrowing history
/// (authors and categories, weighted by frequency), scores available books the user has not read,
/// and breaks ties by popularity. New users get the most borrowed books ("cold start").
/// </summary>
internal sealed class ContentBasedRecommendationService(
    ILoanRepository loans,
    IBookRepository books,
    ICurrentUser currentUser,
    ILogger<ContentBasedRecommendationService> logger) : IRecommendationService
{
    internal const double AuthorWeight = 3.0;
    internal const double CategoryWeight = 2.0;
    internal const double PopularityWeight = 0.5;

    public async Task<IReadOnlyList<RecommendationDto>> GetForCurrentUserAsync(int take = 6, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 20);
        var userId = currentUser.RequireUserId();
        var history = await loans.GetBooksBorrowedByUserAsync(userId, ct);
        var readIds = history.Select(b => b.Id).ToHashSet();

        var results = new List<RecommendationDto>();
        if (history.Count > 0)
        {
            var authorAffinity = Normalize(history.GroupBy(b => b.Author, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase));
            var categoryAffinity = Normalize(history.GroupBy(b => b.CategoryId).ToDictionary(g => g.Key, g => g.Count()));
            var categoryNames = history.Where(b => b.Category is not null)
                .GroupBy(b => b.CategoryId).ToDictionary(g => g.Key, g => g.First().Category!.Name);

            var candidates = await books.GetRecommendationCandidatesAsync(readIds, categoryAffinity.Keys.ToList(),
                authorAffinity.Keys.ToList(), take: 100, ct);
            var popularity = await books.GetBorrowCountsAsync(candidates.Select(c => c.Id).ToList(), ct);
            var maxPopularity = Math.Max(1, popularity.Values.DefaultIfEmpty(0).Max());

            results.AddRange(candidates
                .Select(book =>
                {
                    var a = authorAffinity.GetValueOrDefault(book.Author);
                    var c = categoryAffinity.GetValueOrDefault(book.CategoryId);
                    var p = popularity.GetValueOrDefault(book.Id) / (double)maxPopularity;
                    var score = AuthorWeight * a + CategoryWeight * c + PopularityWeight * p;
                    var reason = a > 0
                        ? $"Because you borrowed books by {book.Author}"
                        : $"Because you enjoy {categoryNames.GetValueOrDefault(book.CategoryId, "this category")}";
                    return new RecommendationDto(book.ToDto(), Math.Round(score, 3), reason);
                })
                .OrderByDescending(r => r.Score)
                .ThenBy(r => r.Book.Title)
                .Take(take));
        }

        if (results.Count < take)
        {
            var exclude = readIds.Concat(results.Select(r => r.Book.Id)).ToList();
            var popular = await books.GetMostBorrowedAvailableAsync(exclude, take - results.Count, ct);
            results.AddRange(popular.Select(b => new RecommendationDto(b.ToDto(), 0, "Popular with other readers")));
        }

        logger.LogDebug("Generated {Count} recommendations for user {UserId} from {HistoryCount} past loans",
            results.Count, userId, history.Count);
        return results;
    }

    /// <summary>Scales counts to 0..1 so that one heavily read author does not dominate everything else.</summary>
    private static Dictionary<TKey, double> Normalize<TKey>(Dictionary<TKey, int> counts) where TKey : notnull
    {
        var max = counts.Values.DefaultIfEmpty(1).Max();
        return counts.ToDictionary(kv => kv.Key, kv => kv.Value / (double)max,
            counts.Comparer);
    }
}

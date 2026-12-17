using Lms.Application.Common.Models;
using Microsoft.EntityFrameworkCore;

namespace Lms.Infrastructure.Persistence.Repositories;

internal static class QueryExtensions
{
    public const char LikeEscape = '\\';

    /// <summary>Builds a "contains" LIKE pattern with wildcard characters in user input escaped.</summary>
    public static string ContainsPattern(string term) =>
        "%" + term.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_")
            .Replace("[", "\\[") + "%";

    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, int page, int pageSize,
        CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<T>(items, page, pageSize, total);
    }
}

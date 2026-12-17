namespace Lms.Application.Common.Models;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrevious => Page > 1;

    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) =>
        new(Items.Select(map).ToList(), Page, PageSize, TotalCount);
}

public abstract record PageQuery
{
    public const int MaxPageSize = 100;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public enum SortDirection
{
    Asc,
    Desc,
}

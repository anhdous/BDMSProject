namespace ApplicationCore.Models;

/// <summary>
/// Non-generic view of a paged result, so Razor partials can render pagination
/// without knowing the item type.
/// </summary>
public interface IPagedResult
{
    int Page { get; }
    int PageSize { get; }
    int TotalCount { get; }
    int TotalPages { get; }
    bool HasPrevious { get; }
    bool HasNext { get; }
    int FirstItemNumber { get; }
    int LastItemNumber { get; }
}

/// <summary>
/// A single page of database records plus the metadata needed to render
/// pagination controls.
/// </summary>
public sealed class PagedResult<T> : IPagedResult
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = PaginationDefaults.DefaultPageSize;
    public int TotalCount { get; init; }

    public int TotalPages => PaginationDefaults.TotalPages(TotalCount, PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
    public int FirstItemNumber => TotalCount == 0 ? 0 : (Page - 1) * PageSize + 1;
    public int LastItemNumber => Math.Min(Page * PageSize, TotalCount);

    public static PagedResult<T> Empty(int pageSize = PaginationDefaults.DefaultPageSize) =>
        new() { Page = 1, PageSize = PaginationDefaults.NormalizePageSize(pageSize) };
}

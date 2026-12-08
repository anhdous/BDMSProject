namespace ApplicationCore.Models;

/// <summary>
/// Shared paging rules. Keeping them in one place means every listing page
/// clamps pages and page sizes the same way.
/// </summary>
public static class PaginationDefaults
{
    public const int DefaultPageSize = 10;

    public static readonly IReadOnlyList<int> AllowedPageSizes = new[] { 10, 25, 50, 100 };

    public static int NormalizePage(int page) => page < 1 ? 1 : page;

    public static int NormalizePageSize(int pageSize) =>
        AllowedPageSizes.Contains(pageSize) ? pageSize : DefaultPageSize;

    public static int TotalPages(int totalCount, int pageSize)
    {
        var size = NormalizePageSize(pageSize);
        return totalCount <= 0 ? 0 : (int)Math.Ceiling(totalCount / (double)size);
    }

    public static int ClampPage(int page, int pageSize, int totalCount)
    {
        var totalPages = TotalPages(totalCount, pageSize);
        var normalized = NormalizePage(page);
        if (totalPages == 0)
        {
            return 1;
        }

        return normalized > totalPages ? totalPages : normalized;
    }

    public static int Offset(int page, int pageSize) =>
        (NormalizePage(page) - 1) * NormalizePageSize(pageSize);

    public static PagedResult<T> Create<T>(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
    {
        var size = NormalizePageSize(pageSize);
        return new PagedResult<T>
        {
            Items = items,
            Page = ClampPage(page, size, totalCount),
            PageSize = size,
            TotalCount = totalCount
        };
    }
}

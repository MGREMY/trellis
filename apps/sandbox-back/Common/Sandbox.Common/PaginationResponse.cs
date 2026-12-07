namespace Sandbox.Common;

/// <summary>One page of a list.</summary>
public sealed record PaginationResponse<T>(
    int PageNumber,
    int PageSize,
    bool HasNextPage,
    bool HasPreviousPage,
    int TotalPages,
    IReadOnlyList<T> Data)
{
    /// <summary>Converts the items and keeps the page.</summary>
    public PaginationResponse<TResult> Select<TResult>(Func<T, TResult> convert)
    {
        return new PaginationResponse<TResult>(
            PageNumber, PageSize, HasNextPage, HasPreviousPage, TotalPages, Data.Select(convert).ToArray());
    }
}

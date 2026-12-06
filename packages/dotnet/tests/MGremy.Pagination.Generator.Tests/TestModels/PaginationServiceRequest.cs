namespace MGremy.Pagination.Generator.Tests.TestModels;

/// <summary>
///     Request for one page of a paginated list: the filters to apply, the sorts, and the page to return.
/// </summary>
/// <param name="PageNumber">Number of the requested page, starting at 1.</param>
/// <param name="PageSize">Maximum number of items in a page.</param>
/// <param name="SortRequests">Sorts to apply, in order of priority (the first one is the main sort).</param>
/// <param name="FilterRequests">Filters to apply, combined from left to right with their own <see cref="FilterServiceRequest.FilterLogic" />.</param>
public sealed record PaginationServiceRequest(
    int PageNumber,
    int PageSize,
    IEnumerable<SortServiceRequest> SortRequests,
    IEnumerable<FilterServiceRequest> FilterRequests);

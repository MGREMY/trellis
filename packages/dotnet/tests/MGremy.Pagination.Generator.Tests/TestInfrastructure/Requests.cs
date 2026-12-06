using MGremy.Pagination;

namespace MGremy.Pagination.Generator.Tests.TestInfrastructure;

/// <summary>Short factories for pagination requests, so tests read like the request they send.</summary>
internal static class Requests
{
    public static FilterRequest Filter(
        string path,
        FilterRequest.Operator op,
        string? value,
        FilterRequest.Logic logic = FilterRequest.Logic.And,
        params FilterRequest[] nested)
    {
        return new FilterRequest(path, op, value, logic, nested);
    }

    public static SortRequest Asc(string path) => new(path, false);

    public static SortRequest Desc(string path) => new(path, true);

    public static PaginationRequest Page(
        int pageNumber = 1,
        int pageSize = 100,
        SortRequest[]? sorts = null,
        FilterRequest[]? filters = null)
    {
        return new PaginationRequest(pageNumber, pageSize, sorts ?? [], filters ?? []);
    }
}

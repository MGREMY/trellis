using FluentValidation;
using MGremy.Pagination;

namespace Sandbox.Common.Http;

/// <summary>The body of a paginated <c>QUERY</c>.</summary>
public sealed record PaginationApiRequest(
    int PageNumber = 1,
    int PageSize = 15,
    IReadOnlyList<SortApiRequest>? SortRequests = null,
    IReadOnlyList<FilterApiRequest>? FilterRequests = null)
{
    public PaginationRequest ToServiceRequest()
    {
        return new PaginationRequest(
            PageNumber,
            PageSize,
            SortRequests?.Select(x => new SortRequest(x.PropertyName, x.IsDescending)) ?? [],
            FilterRequests?.Select(x => x.ToServiceRequest()) ?? []);
    }

    internal sealed class Validator : AbstractValidator<PaginationApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.PageNumber).GreaterThan(0);
            RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
            RuleForEach(x => x.SortRequests).ChildRules(sort => sort.RuleFor(x => x.PropertyName).NotEmpty());
            RuleForEach(x => x.FilterRequests).SetValidator(new FilterApiRequest.Validator());
        }
    }
}

public sealed record SortApiRequest(string PropertyName, bool IsDescending);

/// <param name="Value">Null to compare with null.</param>
public sealed record FilterApiRequest(
    string PropertyName,
    FilterRequest.Operator FilterOperator,
    string? Value,
    FilterRequest.Logic FilterLogic,
    IReadOnlyList<FilterApiRequest>? Filters = null)
{
    public FilterRequest ToServiceRequest()
    {
        return new FilterRequest(
            PropertyName, FilterOperator, Value, FilterLogic, Filters?.Select(x => x.ToServiceRequest()) ?? []);
    }

    internal sealed class Validator : AbstractValidator<FilterApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.PropertyName).NotEmpty();
            RuleFor(x => x.FilterOperator).IsInEnum();
            RuleFor(x => x.FilterLogic).IsInEnum();
            RuleForEach(x => x.Filters).SetValidator(this);
        }
    }
}

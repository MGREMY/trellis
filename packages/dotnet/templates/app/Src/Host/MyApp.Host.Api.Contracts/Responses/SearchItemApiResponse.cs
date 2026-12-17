using MyApp.Services.Abstractions.Responses;

namespace MyApp.Host.Api.Contracts.Responses;

public sealed record SearchItemApiResponse(Guid Id, string Title, string? Description)
{
    public SearchItemApiResponse(SearchItemServiceResponse value)
        : this(value.Id, value.Title, value.Description)
    {
    }
}

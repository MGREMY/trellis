namespace MyApp.Services.Abstractions.Responses;

/// <summary>One result of a search, in the same shape for every module.</summary>
public sealed class SearchItemServiceResponse
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
}

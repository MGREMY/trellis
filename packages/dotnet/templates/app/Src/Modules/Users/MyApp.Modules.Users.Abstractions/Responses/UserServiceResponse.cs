namespace MyApp.Modules.Users.Abstractions.Responses;

public sealed record UserServiceResponse
{
    public required Guid Id { get; init; }
    public required string UserName { get; init; }
    public required string Email { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required uint Version { get; init; }
}

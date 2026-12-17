namespace MyApp.Modules.Roles.Abstractions.Responses;

public sealed record RoleServiceResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required bool IsSystem { get; init; }
    public required IReadOnlyList<Guid> IncludedRoleIds { get; init; }
    public required uint Version { get; init; }
}

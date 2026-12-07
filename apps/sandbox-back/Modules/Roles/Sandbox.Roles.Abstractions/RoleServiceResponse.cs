namespace Sandbox.Roles.Abstractions;

public sealed record RoleServiceResponse(Guid Id, string Name, bool IsSystem, uint Version, IReadOnlyList<Guid> IncludedRoleIds);

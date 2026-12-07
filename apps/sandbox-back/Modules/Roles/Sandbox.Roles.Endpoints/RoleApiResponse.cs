using Sandbox.Roles.Abstractions;

namespace Sandbox.Roles.Endpoints;

public sealed record RoleApiResponse(Guid Id, string Name, bool IsSystem, uint Version, IReadOnlyList<Guid> IncludedRoleIds)
{
    internal static RoleApiResponse From(RoleServiceResponse role)
    {
        return new RoleApiResponse(role.Id, role.Name, role.IsSystem, role.Version, role.IncludedRoleIds);
    }
}

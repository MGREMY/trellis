using MyApp.Modules.Roles.Abstractions.Responses;

namespace MyApp.Modules.Roles.Endpoints.Responses;

public sealed record RoleApiResponse(
    Guid Id,
    string Name,
    bool IsSystem,
    IReadOnlyList<Guid> IncludedRoleIds,
    uint Version)
{
    public RoleApiResponse(RoleServiceResponse value)
        : this(value.Id, value.Name, value.IsSystem, value.IncludedRoleIds, value.Version)
    {
    }
}

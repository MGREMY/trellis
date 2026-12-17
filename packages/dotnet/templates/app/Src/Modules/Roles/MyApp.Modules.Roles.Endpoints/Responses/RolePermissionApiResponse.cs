using MyApp.Modules.Roles.Abstractions.Services;

namespace MyApp.Modules.Roles.Endpoints.Responses;

/// <param name="Active">Whether the module of the permission is active.</param>
public sealed record RolePermissionApiResponse(string Key, bool Granted, bool Active)
{
    public RolePermissionApiResponse(IRoleGetPermissions.Response value)
        // Only the permissions of the active modules are listed
        : this(value.Key, value.Granted, true)
    {
    }
}

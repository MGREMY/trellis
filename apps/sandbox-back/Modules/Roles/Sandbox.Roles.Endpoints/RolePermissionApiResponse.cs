using Sandbox.Roles.Abstractions;

namespace Sandbox.Roles.Endpoints;

/// <param name="Active">Whether the module of the permission is active.</param>
public sealed record RolePermissionApiResponse(string Key, bool Granted, bool Active)
{
    internal static RolePermissionApiResponse From(RolePermissionServiceResponse permission)
    {
        return new RolePermissionApiResponse(permission.Key, permission.Granted, permission.Active);
    }
}

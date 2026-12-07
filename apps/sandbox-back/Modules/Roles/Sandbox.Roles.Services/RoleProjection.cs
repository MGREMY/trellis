using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using System.Linq.Expressions;

namespace Sandbox.Roles.Services;

internal static class RoleProjection
{
    public static readonly Expression<Func<Role, RoleServiceResponse>> ToResponse =
        x => new RoleServiceResponse(x.Id, x.Name, x.IsSystem, x.Version, x.Inclusions.Select(i => i.IncludedRoleId).ToArray());

    public static readonly Func<Role, RoleServiceResponse> ToResponseFunc = ToResponse.Compile();

    /// <summary>The cache key of the permissions of a user.</summary>
    public static string UserKey(Guid userId)
    {
        return $"user:{userId}";
    }

    /// <summary>The cache tag of the users having a role, directly or not.</summary>
    public static string RoleTag(Guid roleId)
    {
        return $"role:{roleId}";
    }
}

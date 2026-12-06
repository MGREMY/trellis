using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;

namespace MGremy.Platform.AspNetCore.Authorization;

/// <summary>
///     Protects endpoints with the permissions of the modules.
/// </summary>
public static class PermissionEndpointExtensions
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        /// <summary>
        ///     Requires a permission: 401 for an anonymous caller, 403 for a user who is unknown to the application or does
        ///     not have it. The application does not start when no declared module defines the permission.
        /// </summary>
        /// <param name="permission">The permission key, such as <c>blogs:write</c>.</param>
        /// <returns>The endpoint builder.</returns>
        public TBuilder RequirePermission(string permission)
        {
            return builder.RequireAuthorization(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(permission))
                .Build());
        }
    }
}

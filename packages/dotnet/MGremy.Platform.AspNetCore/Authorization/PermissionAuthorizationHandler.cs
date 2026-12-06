using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace MGremy.Platform.AspNetCore.Authorization;

internal sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private const string Wildcard = "*";

    private readonly ICurrentUser _user;

    public PermissionAuthorizationHandler(ICurrentUser user)
    {
        _user = user;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        // The policy also requires an authenticated user: nothing to load for an anonymous one
        if (context.User.Identity is not { IsAuthenticated: true }) return;

        var ct = (context.Resource as HttpContext)?.RequestAborted ?? CancellationToken.None;

        if (await _user.GetIdAsync(ct) is null) return;

        var permissions = await _user.GetPermissionsAsync(ct);

        if (permissions.Contains(requirement.Permission) || permissions.Contains(Wildcard))
            context.Succeed(requirement);
    }
}

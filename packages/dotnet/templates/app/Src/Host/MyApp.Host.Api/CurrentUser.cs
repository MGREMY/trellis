using System.Security.Claims;
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Users.Abstractions.Services;

namespace MyApp.Host.Api;

/// <summary>
///     The user of the access token, as known by the application.
/// </summary>
internal sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserGetIdByAuthId _userGetIdByAuthId;
    private readonly IUserGetPermissions _userGetPermissions;

    public CurrentUser(
        IHttpContextAccessor httpContextAccessor,
        IUserGetIdByAuthId userGetIdByAuthId,
        IUserGetPermissions userGetPermissions)
    {
        _httpContextAccessor = httpContextAccessor;
        _userGetIdByAuthId = userGetIdByAuthId;
        _userGetPermissions = userGetPermissions;
    }

    public async Task<Guid?> GetIdAsync(CancellationToken ct = default)
    {
        if (_httpContextAccessor.HttpContext?.User.FindFirstValue(JwtRegisteredClaimNames.Sub) is not { } authId)
            return null;

        return await _userGetIdByAuthId.ExecuteAsync(authId, ct) switch
        {
            ServiceErrorResponse => null,
            Guid id => id
        };
    }

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(CancellationToken ct = default)
    {
        if (await GetIdAsync(ct) is not { } id)
            return new HashSet<string>();

        return await _userGetPermissions.ExecuteAsync(id, ct) switch
        {
            ServiceErrorResponse => new HashSet<string>(),
            string[] permissions => permissions.ToHashSet()
        };
    }
}

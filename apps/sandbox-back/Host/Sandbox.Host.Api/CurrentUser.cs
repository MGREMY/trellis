using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization;
using Sandbox.Roles.Abstractions;
using Sandbox.Users.Abstractions;

namespace Sandbox.Host.Api;

/// <summary>The user of the access token, as known by the users and roles modules. Read once for each request.</summary>
internal sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContext;
    private readonly IUserIdByAuthId _idByAuthId;
    private readonly IUserPermissions _permissions;
    private Task<Guid?>? _id;
    private Task<IReadOnlySet<string>>? _keys;

    public CurrentUser(IHttpContextAccessor httpContext, IUserIdByAuthId idByAuthId, IUserPermissions permissions)
    {
        _httpContext = httpContext;
        _idByAuthId = idByAuthId;
        _permissions = permissions;
    }

    public Task<Guid?> GetIdAsync(CancellationToken ct = default)
    {
        return _id ??= ReadIdAsync(ct);
    }

    public Task<IReadOnlySet<string>> GetPermissionsAsync(CancellationToken ct = default)
    {
        return _keys ??= ReadPermissionsAsync(ct);
    }

    private async Task<Guid?> ReadIdAsync(CancellationToken ct)
    {
        if (_httpContext.HttpContext?.User.FindFirst("sub")?.Value is not { } authId) return null;

        return await _idByAuthId.ExecuteAsync(authId, ct) switch
        {
            Guid id => id,
            ServiceErrorResponse => null,
        };
    }

    private async Task<IReadOnlySet<string>> ReadPermissionsAsync(CancellationToken ct)
    {
        if (await GetIdAsync(ct) is not { } id) return new HashSet<string>();

        return await _permissions.ExecuteAsync(id, ct) switch
        {
            string[] keys => keys.ToHashSet(),
            ServiceErrorResponse => new HashSet<string>(),
        };
    }
}

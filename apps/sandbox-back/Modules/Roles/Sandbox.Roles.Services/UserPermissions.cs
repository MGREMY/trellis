using MGremy.Platform.Abstractions.Caching;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Services;

internal sealed class UserPermissions : IUserPermissions
{
    private readonly AppDbContext _db;
    private readonly IModuleState _modules;
    private readonly ICacheService _cache;

    public UserPermissions(
        AppDbContext db,
        IModuleState modules,
        [FromKeyedServices(RolesModule.Id)] ICacheService cache)
    {
        _db = db;
        _modules = modules;
        _cache = cache;
    }

    public async Task<ServiceResponse<string[]>> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        var granted = await GetGrantedAsync(query, ct);
        // After the cache: it can outlive a restart with other modules
        var known = _modules.ActiveModules.SelectMany(x => x.Permissions);

        return (granted.Contains(Superadmin.AllPermissions) ? known : known.Where(granted.Contains)).ToArray();
    }

    private async Task<string[]> GetGrantedAsync(Guid userId, CancellationToken ct)
    {
        var key = RoleProjection.UserKey(userId);
        if (await _cache.TryGetAsync<string[]>(key, ct) is { HasValue: true } cached) return cached.Value;

        var direct = await _db.UserRoles.Where(x => x.UserId == userId).Select(x => x.RoleId).ToArrayAsync(ct);
        // Not cached: the Worker gives the first role, and could only clear the entry before its transaction is committed
        if (direct is []) return [];

        var roles = RoleGraph.Expand(direct, await _db.RoleInclusions.AsNoTracking().ToArrayAsync(ct));
        var granted = await _db.RolePermissions
            .Where(x => roles.Contains(x.RoleId))
            .Select(x => x.Key)
            .Distinct()
            .ToArrayAsync(ct);
        await _cache.SetAsync(key, granted, roles.Select(RoleProjection.RoleTag).ToArray(), ct);

        return granted;
    }
}

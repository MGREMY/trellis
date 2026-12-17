using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Caching.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.Models;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Contracts;
using MyApp.Modules.Roles.Services.CacheModels;
using MyApp.Modules.Roles.Services.Helpers;

namespace MyApp.Modules.Roles.Services.Services;

internal sealed class UserGetPermissions : IUserGetPermissions
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;
    private readonly IModuleState _moduleState;

    public UserGetPermissions(
        AppDbContext db,
        IModuleState moduleState,
        [FromKeyedServices(RolesModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _moduleState = moduleState;
        _cacheService = cacheService;
    }

    public async Task<ServiceResponse<string[]>> ExecuteAsync(Guid userId, CancellationToken ct = default)
    {
        var granted = await GetGrantedAsync(userId, ct);

        // Not cached: an entry can outlive a restart with other modules
        var known = _moduleState.ActiveModules.SelectMany(x => x.Permissions);

        return granted.Contains(ModelConstant.AllPermissions)
            ? known.ToArray()
            : known.Where(x => granted.Contains(x)).ToArray();
    }

    private async Task<string[]> GetGrantedAsync(Guid userId, CancellationToken ct)
    {
        // Cached: read by every request. Not with GetOrSetAsync, the tags are only known once the roles are read
        var key = RolesConstant.Cache.UserPermissionsKey(userId);
        var cached = await _cacheService.TryGetAsync<CacheUserPermissions>(key, ct);

        if (cached.HasValue)
            return cached.Value.Keys;

        var userRoleIds = await _db.UserRoles
            .Where(x => x.UserId == userId)
            .Select(x => x.RoleId)
            .ToArrayAsync(ct);

        // Not cached: no role to tag the entry with
        if (userRoleIds is [])
            return [];

        var inclusions = await _db.RoleInclusions
            .AsNoTracking()
            .ToArrayAsync(ct);
        var roleIds = RoleInclusionHelper.Expand(userRoleIds, inclusions);

        var permissions = new CacheUserPermissions
        {
            Keys = await _db.RolePermissions
                .Where(x => roleIds.Contains(x.RoleId))
                .Select(x => x.Key)
                .Distinct()
                .ToArrayAsync(ct)
        };

        await _cacheService.SetAsync(
            key: key,
            value: permissions,
            tags: roleIds.Select(RolesConstant.Cache.RoleTag).ToArray(),
            ct: ct);

        return permissions.Keys;
    }
}

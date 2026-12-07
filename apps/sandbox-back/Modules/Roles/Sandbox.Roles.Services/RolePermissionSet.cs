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

internal sealed class RolePermissionSet : IRolePermissionSet
{
    private readonly AppDbContext _db;
    private readonly IModuleState _modules;
    private readonly ICacheService _cache;

    public RolePermissionSet(
        AppDbContext db,
        IModuleState modules,
        [FromKeyedServices(RolesModule.Id)] ICacheService cache)
    {
        _db = db;
        _modules = modules;
        _cache = cache;
    }

    public async Task<ServiceResponse> ExecuteAsync(IRolePermissionSet.Request query, CancellationToken ct = default)
    {
        if (await _db.Roles.FirstOrDefaultAsync(x => x.Id == query.RoleId, ct) is not { } role)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        if (role.IsSystem) return ServiceErrorResponse.Conflict(RolesErrors.SystemRole);

        var existing = await _db.RolePermissions.FindAsync([query.RoleId, query.Key], ct);
        if (existing is not null == query.Granted) return new ServiceSuccessResponse();

        if (existing is not null)
            _db.RolePermissions.Remove(existing);
        // Only the active modules say which keys exist: one of an inactive module can be revoked, not granted
        else if (_modules.ActiveModules.SelectMany(x => x.Permissions).Contains(query.Key))
            _db.RolePermissions.Add(new RolePermission { RoleId = query.RoleId, Key = query.Key });
        else
            return ServiceErrorResponse.NotFound(RolesErrors.UnknownPermission);

        await _db.SaveChangesAsync(ct);
        await _cache.RemoveByTagAsync(RoleProjection.RoleTag(query.RoleId), ct);

        return new ServiceSuccessResponse();
    }
}

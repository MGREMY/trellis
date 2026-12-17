using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Caching.Abstractions;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Models;
using MyApp.Domain.Specifications.RoleSpecifications;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Contracts;

namespace MyApp.Modules.Roles.Services.Services;

internal sealed class RoleSetPermission : IRoleSetPermission
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;
    private readonly IModuleState _moduleState;

    public RoleSetPermission(
        AppDbContext db,
        IModuleState moduleState,
        [FromKeyedServices(RolesModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _moduleState = moduleState;
        _cacheService = cacheService;
    }

    public async Task<ServiceResponse> ExecuteAsync(IRoleSetPermission.Request query, CancellationToken ct = default)
    {
        var role = await _db.Roles
            .Spec(new RoleHasIdSpec(query.RoleId))
            .FirstOrDefaultAsync(ct);

        if (role is null)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        if (role.IsSystem)
            return ServiceErrorResponse.Conflict(RolesErrors.SystemRole);

        var permission = await _db.RolePermissions
            .FirstOrDefaultAsync(x => x.RoleId == role.Id && x.Key == query.Key, ct);

        if (permission is not null == query.Granted)
            return new ServiceSuccessResponse();

        if (permission is not null)
            _db.RolePermissions.Remove(permission);
        // Only the active modules tell which permissions exist: the one of an inactive module can only be taken back
        else if (_moduleState.ActiveModules.Any(x => x.Permissions.Contains(query.Key)))
            _db.RolePermissions.Add(new RolePermission { RoleId = role.Id, Key = query.Key });
        else
            return ServiceErrorResponse.NotFound(RolesErrors.UnknownPermission);

        await _db.SaveChangesAsync(ct);
        await _cacheService.RemoveByTagAsync(RolesConstant.Cache.RoleTag(role.Id), ct);

        return new ServiceSuccessResponse();
    }
}

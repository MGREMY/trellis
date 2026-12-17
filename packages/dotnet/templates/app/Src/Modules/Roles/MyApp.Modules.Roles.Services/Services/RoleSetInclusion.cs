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
using MyApp.Modules.Roles.Services.Helpers;

namespace MyApp.Modules.Roles.Services.Services;

internal sealed class RoleSetInclusion : IRoleSetInclusion
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;

    public RoleSetInclusion(AppDbContext db, [FromKeyedServices(RolesModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _cacheService = cacheService;
    }

    public async Task<ServiceResponse> ExecuteAsync(IRoleSetInclusion.Request query, CancellationToken ct = default)
    {
        var role = await _db.Roles
            .Spec(new RoleHasIdSpec(query.RoleId))
            .FirstOrDefaultAsync(ct);

        if (role is null)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        if (role.IsSystem)
            return ServiceErrorResponse.Conflict(RolesErrors.SystemRole);

        if (!await _db.Roles.Spec(new RoleHasIdSpec(query.IncludedRoleId)).AnyAsync(ct))
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        var inclusions = await _db.RoleInclusions.ToArrayAsync(ct);
        var inclusion = inclusions
            .FirstOrDefault(x => x.RoleId == role.Id && x.IncludedRoleId == query.IncludedRoleId);

        if (inclusion is not null == query.Granted)
            return new ServiceSuccessResponse();

        if (inclusion is not null)
            _db.RoleInclusions.Remove(inclusion);
        else if (RoleInclusionHelper.Expand([query.IncludedRoleId], inclusions).Contains(role.Id))
            return ServiceErrorResponse.Conflict(RolesErrors.InclusionCycle);
        else
            _db.RoleInclusions.Add(new RoleInclusion { RoleId = role.Id, IncludedRoleId = query.IncludedRoleId });

        await _db.SaveChangesAsync(ct);
        await _cacheService.RemoveByTagAsync(RolesConstant.Cache.RoleTag(role.Id), ct);

        return new ServiceSuccessResponse();
    }
}

using MGremy.Platform.Abstractions.Caching;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Services;

internal sealed class RoleInclusionSet : IRoleInclusionSet
{
    private readonly AppDbContext _db;
    private readonly ICacheService _cache;

    public RoleInclusionSet(AppDbContext db, [FromKeyedServices(RolesModule.Id)] ICacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<ServiceResponse> ExecuteAsync(IRoleInclusionSet.Request query, CancellationToken ct = default)
    {
        if (await _db.Roles.FirstOrDefaultAsync(x => x.Id == query.RoleId, ct) is not { } role)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        if (role.IsSystem) return ServiceErrorResponse.Conflict(RolesErrors.SystemRole);

        if (!await _db.Roles.AnyAsync(x => x.Id == query.IncludedRoleId, ct)) return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        var inclusions = await _db.RoleInclusions.ToArrayAsync(ct);
        var existing = inclusions.FirstOrDefault(x => x.RoleId == query.RoleId && x.IncludedRoleId == query.IncludedRoleId);
        if (existing is not null == query.Included) return new ServiceSuccessResponse();

        if (existing is not null)
            _db.RoleInclusions.Remove(existing);
        else if (RoleGraph.Expand([query.IncludedRoleId], inclusions).Contains(query.RoleId))
            return ServiceErrorResponse.Conflict(RolesErrors.InclusionCycle);
        else
            _db.RoleInclusions.Add(new RoleInclusion { RoleId = query.RoleId, IncludedRoleId = query.IncludedRoleId });

        await _db.SaveChangesAsync(ct);
        await _cache.RemoveByTagAsync(RoleProjection.RoleTag(query.RoleId), ct);

        return new ServiceSuccessResponse();
    }
}

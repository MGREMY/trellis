using MGremy.Platform.Abstractions.Caching;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Services;

internal sealed class RoleDelete : IRoleDelete
{
    private readonly AppDbContext _db;
    private readonly ICacheService _cache;

    public RoleDelete(AppDbContext db, [FromKeyedServices(RolesModule.Id)] ICacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<ServiceResponse> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        if (await _db.Roles.FirstOrDefaultAsync(x => x.Id == query, ct) is not { } role)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        if (role.IsSystem) return ServiceErrorResponse.Conflict(RolesErrors.SystemRole);

        _db.Roles.Remove(role);
        await _db.SaveChangesAsync(ct);
        await _cache.RemoveByTagAsync(RoleProjection.RoleTag(role.Id), ct);

        return new ServiceSuccessResponse();
    }
}

using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Caching.Abstractions;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.Models;
using MyApp.Domain.Specifications.RoleSpecifications;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Contracts;

namespace MyApp.Modules.Roles.Services.Services;

internal sealed class RoleDeleteById : IRoleDeleteById
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;

    public RoleDeleteById(AppDbContext db, [FromKeyedServices(RolesModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _cacheService = cacheService;
    }

    public async Task<ServiceResponse> ExecuteAsync(Guid id, CancellationToken ct = default)
    {
        var role = await _db.Roles
            .Spec(new RoleHasIdSpec(id))
            .FirstOrDefaultAsync(ct);

        if (role is null)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        if (role.IsSystem)
            return ServiceErrorResponse.Conflict(RolesErrors.SystemRole);

        _db.Roles.Remove(role);

        await _db.SaveChangesAsync(ct);
        await _cacheService.RemoveByTagAsync(RolesConstant.Cache.RoleTag(role.Id), ct);

        return new ServiceSuccessResponse();
    }
}

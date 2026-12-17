using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models;
using MyApp.Domain.Specifications.RoleSpecifications;
using MyApp.Modules.Roles.Abstractions.Responses;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Contracts;
using MyApp.Modules.Roles.Services.ServiceProjections;

namespace MyApp.Modules.Roles.Services.Services;

internal sealed class RoleGetById : IRoleGetById
{
    private readonly AppDbContext _db;

    public RoleGetById(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<RoleServiceResponse>> ExecuteAsync(Guid id, CancellationToken ct = default)
    {
        var role = await _db.Roles
            .Spec(new RoleHasIdSpec(id))
            .Select(RoleProjection.ToRoleServiceResponse)
            .FirstOrDefaultAsync(ct);

        if (role is null)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        return role;
    }
}

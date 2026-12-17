using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models;
using MyApp.Domain.Specifications.RoleSpecifications;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Contracts;

namespace MyApp.Modules.Roles.Services.Services;

internal sealed class RoleGetPermissions : IRoleGetPermissions
{
    private readonly AppDbContext _db;
    private readonly IModuleState _moduleState;

    public RoleGetPermissions(AppDbContext db, IModuleState moduleState)
    {
        _db = db;
        _moduleState = moduleState;
    }

    public async Task<ServiceResponse<IRoleGetPermissions.Response[]>> ExecuteAsync(
        Guid id,
        CancellationToken ct = default)
    {
        var granted = await _db.Roles
            .Spec(new RoleHasIdSpec(id))
            .Select(x => x.Permissions.Select(y => y.Key).ToArray())
            .FirstOrDefaultAsync(ct);

        if (granted is null)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        var hasAll = granted.Contains(ModelConstant.AllPermissions);

        return _moduleState.ActiveModules
            .SelectMany(x => x.Permissions)
            .Select(x => new IRoleGetPermissions.Response(x, hasAll || granted.Contains(x)))
            .ToArray();
    }
}

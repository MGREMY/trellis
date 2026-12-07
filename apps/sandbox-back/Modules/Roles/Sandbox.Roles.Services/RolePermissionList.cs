using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Services;

internal sealed class RolePermissionList : IRolePermissionList
{
    private readonly AppDbContext _db;
    private readonly IModuleState _modules;

    public RolePermissionList(AppDbContext db, IModuleState modules)
    {
        _db = db;
        _modules = modules;
    }

    public async Task<ServiceResponse<RolePermissionServiceResponse[]>> ExecuteAsync(
        IRolePermissionList.Request query,
        CancellationToken ct = default)
    {
        if (!await _db.Roles.AnyAsync(x => x.Id == query.RoleId, ct)) return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        var granted = await _db.RolePermissions.Where(x => x.RoleId == query.RoleId).Select(x => x.Key).ToArrayAsync(ct);
        var all = granted.Contains(Superadmin.AllPermissions);
        var active = _modules.ActiveModules.SelectMany(x => x.Permissions).ToArray();
        var inactive = query.All ? granted.Except(active).Where(x => x != Superadmin.AllPermissions) : [];

        return active.Select(x => new RolePermissionServiceResponse(x, all || granted.Contains(x), true))
            .Concat(inactive.Select(x => new RolePermissionServiceResponse(x, true, false)))
            .ToArray();
    }
}

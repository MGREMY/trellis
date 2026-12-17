using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Models;
using MyApp.Domain.Specifications.RoleSpecifications;
using MyApp.Modules.Roles.Abstractions.Responses;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Contracts;
using MyApp.Modules.Roles.Services.ServiceProjections;

namespace MyApp.Modules.Roles.Services.Services;

internal sealed class RoleUpdate : IRoleUpdate
{
    private readonly AppDbContext _db;

    public RoleUpdate(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<RoleServiceResponse>> ExecuteAsync(
        IRoleUpdate.Request query,
        CancellationToken ct = default)
    {
        var role = await _db.Roles
            .Include(x => x.Inclusions)
            .Spec(new RoleHasIdSpec(query.Id))
            .FirstOrDefaultAsync(ct);

        if (role is null)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        if (role.IsSystem)
            return ServiceErrorResponse.Conflict(RolesErrors.SystemRole);

        if (await IsNameTakenAsync(query, ct))
            return NameTaken(query.Name);

        role.Name = query.Name;
        // The version read by the caller: saving is a conflict when the role changed since
        _db.Entry(role).Property(x => x.Version).OriginalValue = query.Version;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (exception is not DbUpdateConcurrencyException)
        {
            // Another request took the name after the check
            if (await IsNameTakenAsync(query, ct))
                return NameTaken(query.Name);

            throw;
        }

        return RoleProjection.ToRoleServiceResponseFunc(role);
    }

    private static ServiceErrorResponse NameTaken(string name)
    {
        return ServiceErrorResponse.Conflict(
            RolesErrors.NameTaken,
            new Dictionary<string, object?> { [nameof(Role.Name)] = name });
    }

    private Task<bool> IsNameTakenAsync(IRoleUpdate.Request query, CancellationToken ct)
    {
        return _db.Roles
            .Spec(new RoleHasNameSpec(query.Name).And(new RoleHasIdSpec(query.Id).Not()))
            .AnyAsync(ct);
    }
}

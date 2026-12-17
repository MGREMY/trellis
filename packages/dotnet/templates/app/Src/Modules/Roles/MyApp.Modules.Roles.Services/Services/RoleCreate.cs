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

internal sealed class RoleCreate : IRoleCreate
{
    private readonly AppDbContext _db;

    public RoleCreate(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<RoleServiceResponse>> ExecuteAsync(
        IRoleCreate.Request query,
        CancellationToken ct = default)
    {
        if (await IsNameTakenAsync(query.Name, ct))
            return NameTaken(query.Name);

        var role = new Role
        {
            Name = query.Name,
            IsSystem = false
        };

        _db.Roles.Add(role);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Another request took the name after the check
            if (await IsNameTakenAsync(query.Name, ct))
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

    private Task<bool> IsNameTakenAsync(string name, CancellationToken ct)
    {
        return _db.Roles
            .Spec(new RoleHasNameSpec(name))
            .AnyAsync(ct);
    }
}

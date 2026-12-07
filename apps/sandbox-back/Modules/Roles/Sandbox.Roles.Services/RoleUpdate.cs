using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Data;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Services;

internal sealed class RoleUpdate : IRoleUpdate
{
    private readonly AppDbContext _db;

    public RoleUpdate(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<RoleServiceResponse>> ExecuteAsync(IRoleUpdate.Request query, CancellationToken ct = default)
    {
        if (await _db.Roles.Include(x => x.Inclusions).FirstOrDefaultAsync(x => x.Id == query.Id, ct) is not { } role)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        if (role.IsSystem) return ServiceErrorResponse.Conflict(RolesErrors.SystemRole);

        if (await IsTakenAsync(query, ct)) return NameTaken(query.Name);

        role.Name = query.Name;
        try
        {
            return await _db.SaveVersionedAsync(role, query.Version, ct) switch
            {
                ServiceErrorResponse error => error,
                ServiceSuccessResponse => RoleProjection.ToResponseFunc(role),
            };
        }
        catch (DbUpdateException exception) when (exception is not DbUpdateConcurrencyException)
        {
            // Another request took the name after the check
            if (await IsTakenAsync(query, ct)) return NameTaken(query.Name);

            throw;
        }
    }

    private static ServiceErrorResponse NameTaken(string name)
    {
        return ServiceErrorResponse.Conflict(RolesErrors.NameTaken, new Dictionary<string, object?> { ["name"] = name });
    }

    private Task<bool> IsTakenAsync(IRoleUpdate.Request query, CancellationToken ct)
    {
        return _db.Roles.AnyAsync(x => x.Name == query.Name && x.Id != query.Id, ct);
    }
}

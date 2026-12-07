using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Services;

internal sealed class RoleCreate : IRoleCreate
{
    private readonly AppDbContext _db;

    public RoleCreate(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<RoleServiceResponse>> ExecuteAsync(string query, CancellationToken ct = default)
    {
        if (await IsTakenAsync(query, ct)) return NameTaken(query);

        var role = new Role { Name = query };
        _db.Roles.Add(role);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (exception is not DbUpdateConcurrencyException)
        {
            // Another request took the name after the check
            if (await IsTakenAsync(query, ct)) return NameTaken(query);

            throw;
        }

        return RoleProjection.ToResponseFunc(role);
    }

    private static ServiceErrorResponse NameTaken(string name)
    {
        return ServiceErrorResponse.Conflict(RolesErrors.NameTaken, new Dictionary<string, object?> { ["name"] = name });
    }

    private Task<bool> IsTakenAsync(string name, CancellationToken ct)
    {
        return _db.Roles.AnyAsync(x => x.Name == name, ct);
    }
}

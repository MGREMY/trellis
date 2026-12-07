using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Services;

internal sealed class RoleListByUser : IRoleListByUser
{
    private readonly AppDbContext _db;

    public RoleListByUser(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<RoleServiceResponse[]>> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        return await _db.Roles
            .Where(x => x.Users.Any(u => u.UserId == query))
            .OrderBy(x => x.Name)
            .Select(RoleProjection.ToResponse)
            .ToArrayAsync(ct);
    }
}

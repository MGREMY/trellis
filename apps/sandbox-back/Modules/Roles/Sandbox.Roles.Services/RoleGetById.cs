using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Services;

internal sealed class RoleGetById : IRoleGetById
{
    private readonly AppDbContext _db;

    public RoleGetById(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<RoleServiceResponse>> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        return await _db.Roles.Where(x => x.Id == query).Select(RoleProjection.ToResponse).FirstOrDefaultAsync(ct) is { } role
            ? role
            : ServiceErrorResponse.NotFound(RolesErrors.NotFound);
    }
}

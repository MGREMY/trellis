using MGremy.Pagination;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Common;
using Sandbox.Domain;
using Sandbox.Domain.Common;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Services;

[PaginationHandlerFor<Role>]
internal sealed class RoleList : IRoleList
{
    private readonly AppDbContext _db;

    public RoleList(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<PaginationResponse<RoleServiceResponse>>> ExecuteAsync(
        PaginationRequest query,
        CancellationToken ct = default)
    {
        return await _db.Roles
            // The pages would overlap without an order; the one of the request replaces it
            .OrderBy(x => x.Id)
            .ProcessPaginationRequest(query, out var countAsync)
            .Select(RoleProjection.ToResponse)
            .ToPageAsync(query, countAsync, ct);
    }
}

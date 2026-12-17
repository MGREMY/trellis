using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Models;
using MyApp.Modules.Roles.Abstractions.Responses;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Services.ServiceProjections;
using MyApp.Services;
using MyApp.Services.Abstractions.Requests;
using MyApp.Services.Abstractions.Responses;
using MyApp.Services.Extensions;

namespace MyApp.Modules.Roles.Services.Services;

[PaginationHandlerFor<Role>]
internal sealed class RoleGet : IRoleGet
{
    private readonly AppDbContext _db;

    public RoleGet(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<PaginationServiceResponse<RoleServiceResponse>>> ExecuteAsync(
        PaginationServiceRequest query,
        CancellationToken ct = default)
    {
        return await _db.Roles
            .AsNoTracking()
            // The pages would overlap without an order. The sorts of the request replace it
            .OrderBy(x => x.Id)
            .ProcessPaginationRequest(query, out var countAsync)
            .Select(RoleProjection.ToRoleServiceResponse)
            .ToPagedResponseAsync(query.PageNumber, query.PageSize, countAsync, ct);
    }
}

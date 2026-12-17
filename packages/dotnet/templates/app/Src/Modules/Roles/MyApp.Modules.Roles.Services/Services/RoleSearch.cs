using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models;
using MyApp.Domain.Specifications.RoleSpecifications;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Services.ServiceProjections;
using MyApp.Services.Abstractions.Requests;
using MyApp.Services.Abstractions.Responses;

namespace MyApp.Modules.Roles.Services.Services;

internal sealed class RoleSearch : IRoleSearch
{
    private readonly AppDbContext _db;

    public RoleSearch(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<SearchItemServiceResponse[]>> ExecuteAsync(
        SearchServiceRequest query,
        CancellationToken ct = default)
    {
        return await _db.Roles
            .Spec(new RoleMatchesTextSpec(query.Query))
            .OrderBy(x => x.Name)
            .Take(query.Take)
            .Select(RoleProjection.ToSearchItemServiceResponse)
            .ToArrayAsync(ct);
    }
}

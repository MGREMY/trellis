using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models;
using MyApp.Domain.Specifications.UserSpecifications;
using MyApp.Modules.Users.Abstractions.Services;
using MyApp.Modules.Users.Services.ServiceProjections;
using MyApp.Services.Abstractions.Requests;
using MyApp.Services.Abstractions.Responses;

namespace MyApp.Modules.Users.Services.Services;

internal sealed class UserSearch : IUserSearch
{
    private readonly AppDbContext _db;

    public UserSearch(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<SearchItemServiceResponse[]>> ExecuteAsync(
        SearchServiceRequest query,
        CancellationToken ct = default)
    {
        return await _db.Users
            .Spec(new UserMatchesTextSpec(query.Query))
            .OrderBy(x => x.UserName)
            .Take(query.Take)
            .Select(UserProjection.ToSearchItemServiceResponse)
            .ToArrayAsync(ct);
    }
}

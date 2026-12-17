using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Models;
using MyApp.Modules.Users.Abstractions.Responses;
using MyApp.Modules.Users.Abstractions.Services;
using MyApp.Modules.Users.Services.ServiceProjections;
using MyApp.Services;
using MyApp.Services.Abstractions.Requests;
using MyApp.Services.Abstractions.Responses;
using MyApp.Services.Extensions;

namespace MyApp.Modules.Users.Services.Services;

[PaginationHandlerFor<User>]
internal sealed class UserGet : IUserGet
{
    private readonly AppDbContext _db;

    public UserGet(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<PaginationServiceResponse<UserServiceResponse>>> ExecuteAsync(
        PaginationServiceRequest query,
        CancellationToken ct = default)
    {
        return await _db.Users
            .AsNoTracking()
            // The pages would overlap without an order. The sorts of the request replace it
            .OrderBy(x => x.Id)
            .ProcessPaginationRequest(query, out var countAsync)
            .Select(UserProjection.ToUserServiceResponse)
            .ToPagedResponseAsync(query.PageNumber, query.PageSize, countAsync, ct);
    }
}

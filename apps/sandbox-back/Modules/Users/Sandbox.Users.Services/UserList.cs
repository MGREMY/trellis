using MGremy.Pagination;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Common;
using Sandbox.Domain;
using Sandbox.Domain.Common;
using Sandbox.Domain.Users;
using Sandbox.Users.Abstractions;
using Sandbox.Users.Contracts;

namespace Sandbox.Users.Services;

[PaginationHandlerFor<User>]
internal sealed class UserList : IUserList
{
    private readonly AppDbContext _db;

    public UserList(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<PaginationResponse<UserServiceResponse>>> ExecuteAsync(
        PaginationRequest query,
        CancellationToken ct = default)
    {
        return await _db.Users
            // The pages would overlap without an order; the one of the request replaces it
            .OrderBy(x => x.Id)
            .ProcessPaginationRequest(query, out var countAsync)
            .Select(UserProjection.ToResponse)
            .ToPageAsync(query, countAsync, ct);
    }
}

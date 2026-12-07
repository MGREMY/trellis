using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Users;
using Sandbox.Users.Abstractions;
using Sandbox.Users.Contracts;

namespace Sandbox.Users.Services;

internal sealed class UserGetById : IUserGetById
{
    private readonly AppDbContext _db;

    public UserGetById(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<UserServiceResponse>> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        return await _db.Users.Where(x => x.Id == query).Select(UserProjection.ToResponse).FirstOrDefaultAsync(ct) is { } user
            ? user
            : ServiceErrorResponse.NotFound(UsersErrors.NotFound);
    }
}

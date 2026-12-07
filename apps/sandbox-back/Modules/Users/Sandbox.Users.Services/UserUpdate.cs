using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Data;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Common;
using Sandbox.Domain.Users;
using Sandbox.Users.Abstractions;
using Sandbox.Users.Contracts;

namespace Sandbox.Users.Services;

internal sealed class UserUpdate : IUserUpdate
{
    private readonly AppDbContext _db;

    public UserUpdate(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<UserServiceResponse>> ExecuteAsync(IUserUpdate.Request query, CancellationToken ct = default)
    {
        if (await _db.Users.FirstOrDefaultAsync(x => x.Id == query.Id, ct) is not { } user)
            return ServiceErrorResponse.NotFound(UsersErrors.NotFound);

        user.UserName = query.UserName;
        user.Email = query.Email;
        user.SetUpdatedAtData();

        return await _db.SaveVersionedAsync(user, query.Version, ct) switch
        {
            ServiceErrorResponse error => error,
            ServiceSuccessResponse => UserProjection.ToResponseFunc(user),
        };
    }
}

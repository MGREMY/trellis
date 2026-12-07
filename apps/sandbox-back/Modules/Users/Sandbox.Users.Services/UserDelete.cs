using MGremy.Platform.Abstractions.Caching;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain;
using Sandbox.Domain.Common;
using Sandbox.Domain.Users;
using Sandbox.Roles.Abstractions;
using Sandbox.Users.Abstractions;
using Sandbox.Users.Contracts;

namespace Sandbox.Users.Services;

internal sealed class UserDelete : IUserDelete
{
    private readonly AppDbContext _db;
    private readonly IUserIsLastSuperadmin _isLastSuperadmin;
    private readonly IMessageBus _bus;
    private readonly ICacheService _cache;

    public UserDelete(
        AppDbContext db,
        IUserIsLastSuperadmin isLastSuperadmin,
        IMessageBus bus,
        [FromKeyedServices(UsersModule.Id)] ICacheService cache)
    {
        _db = db;
        _isLastSuperadmin = isLastSuperadmin;
        _bus = bus;
        _cache = cache;
    }

    public async Task<ServiceResponse> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        if (await _db.Users.FirstOrDefaultAsync(x => x.Id == query, ct) is not { } user)
            return ServiceErrorResponse.NotFound(UsersErrors.NotFound);

        switch (await _isLastSuperadmin.ExecuteAsync(query, ct))
        {
            case ServiceErrorResponse error:
                return error;
            case true:
                return ServiceErrorResponse.Conflict(UsersErrors.LastSuperadmin);
        }

        user.SetSoftDeletableData();
        await _bus.PublishAsync(new UserDeleted(user.Id), ct);
        await _db.SaveChangesAsync(ct);
        await _cache.RemoveAsync(UserProjection.AuthIdKey(user.AuthId), ct);

        return new ServiceSuccessResponse();
    }
}

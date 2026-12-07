using MGremy.Platform.Abstractions.Caching;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain;
using Sandbox.Domain.Common;
using Sandbox.Domain.Users;
using Sandbox.Users.Abstractions;
using Sandbox.Users.Contracts;

namespace Sandbox.Users.Services;

internal sealed class UserSync : IUserSync
{
    private readonly AppDbContext _db;
    private readonly IMessageBus _bus;
    private readonly ICacheService _cache;

    public UserSync(
        AppDbContext db,
        IMessageBus bus,
        [FromKeyedServices(UsersModule.Id)] ICacheService cache)
    {
        _db = db;
        _bus = bus;
        _cache = cache;
    }

    public async Task<ServiceResponse> ExecuteAsync(IUserSync.Request query, CancellationToken ct = default)
    {
        if (await FindAsync(query.AuthId, ct) is { } existing) return Accept(existing);

        var user = new User { Id = Guid.CreateVersion7(), AuthId = query.AuthId, UserName = query.UserName, Email = query.Email };
        _db.Users.Add(user.SetCreatedAtData());
        await _bus.PublishAsync(new UserCreated(user.Id), ct);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (_db.Users.Entry(user).State is EntityState.Added)
        {
            // Two first sign-ins at the same time: the other one created the user
            if (await FindAsync(query.AuthId, ct) is { } created) return Accept(created);

            throw;
        }

        // A request sent before the sign-in may have cached that the user does not exist
        await _cache.RemoveAsync(UserProjection.AuthIdKey(query.AuthId), ct);

        return new ServiceSuccessResponse();
    }

    private static ServiceResponse Accept(User user)
    {
        return user.IsDeleted ? ServiceErrorResponse.Forbidden(UsersErrors.Deleted) : new ServiceSuccessResponse();
    }

    private Task<User?> FindAsync(string authId, CancellationToken ct)
    {
        return _db.Users
            .AsNoTracking()
            .IgnoreQueryFilters([ModelConstant.SoftDeletionFilter])
            .FirstOrDefaultAsync(x => x.AuthId == authId, ct);
    }
}

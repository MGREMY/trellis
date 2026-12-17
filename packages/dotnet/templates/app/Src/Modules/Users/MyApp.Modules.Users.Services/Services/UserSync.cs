using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Caching.Abstractions;
using MGremy.Platform.Messaging.Abstractions;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Models;
using MyApp.Domain.Models.Models.Interface;
using MyApp.Domain.Specifications.UserSpecifications;
using MyApp.Modules.Users.Abstractions.Services;
using MyApp.Modules.Users.Contracts;
using MyApp.Modules.Users.Services.ServiceProjections;

namespace MyApp.Modules.Users.Services.Services;

internal sealed class UserSync : IUserSync
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;
    private readonly IMessageBus _messageBus;

    public UserSync(
        AppDbContext db,
        IMessageBus messageBus,
        [FromKeyedServices(UsersModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _messageBus = messageBus;
        _cacheService = cacheService;
    }

    public async Task<ServiceResponse> ExecuteAsync(IUserSync.Request query, CancellationToken ct = default)
    {
        var user = await FindAsync(query.AuthId, ct) ?? await CreateAsync(query, ct);

        if (user.IsDeleted)
            return ServiceErrorResponse.Forbidden(UsersErrors.Deleted);

        // Read by the requests that follow the sign-in. Also replaces a null cached before the user was created
        await _cacheService.SetAsync<Guid?>(UsersConstant.Cache.UserIdKey(user.AuthId), user.Id, ct: ct);
        await _cacheService.SetAsync(
            key: UsersConstant.Cache.UserKey(user.Id),
            value: UserProjection.ToCacheUserFunc(user),
            ct: ct);

        return new ServiceSuccessResponse();
    }

    private async Task<User> CreateAsync(IUserSync.Request query, CancellationToken ct)
    {
        var user = new User
            {
                AuthId = query.AuthId,
                UserName = query.UserName,
                Email = query.Email
            }
            .SetCreatedAtData();

        _db.Users.Add(user);
        await _messageBus.PublishOnSaveAsync(UsersModule.Id, new UserCreated(user.Id), ct);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Two first sign-ins at the same time: the other one created the user
            if (await FindAsync(query.AuthId, ct) is { } created)
                return created;

            throw;
        }

        return user;
    }

    private Task<User?> FindAsync(string authId, CancellationToken ct)
    {
        return _db.Users
            .AsNoTracking()
            // A deleted user must be found, to be refused instead of created again
            .IgnoreQueryFilters([ModelConstant.SoftDeletionFilter])
            .Spec(new UserHasAuthIdSpec(authId))
            .FirstOrDefaultAsync(ct);
    }
}

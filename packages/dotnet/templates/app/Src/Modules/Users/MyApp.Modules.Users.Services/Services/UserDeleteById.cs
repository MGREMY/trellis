using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Caching.Abstractions;
using MGremy.Platform.Messaging.Abstractions;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Models.Interface;
using MyApp.Domain.Specifications.UserSpecifications;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Users.Abstractions.Services;
using MyApp.Modules.Users.Contracts;

namespace MyApp.Modules.Users.Services.Services;

internal sealed class UserDeleteById : IUserDeleteById
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;
    private readonly IMessageBus _messageBus;
    private readonly IUserIsLastSuperadmin _userIsLastSuperadmin;

    public UserDeleteById(
        AppDbContext db,
        IUserIsLastSuperadmin userIsLastSuperadmin,
        IMessageBus messageBus,
        [FromKeyedServices(UsersModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _userIsLastSuperadmin = userIsLastSuperadmin;
        _messageBus = messageBus;
        _cacheService = cacheService;
    }

    public async Task<ServiceResponse> ExecuteAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _db.Users
            .Spec(new UserHasIdSpec(id))
            .FirstOrDefaultAsync(ct);

        if (user is null)
            return ServiceErrorResponse.NotFound(UsersErrors.NotFound);

        switch (await _userIsLastSuperadmin.ExecuteAsync(user.Id, ct))
        {
            case ServiceErrorResponse error:
                return error;
            case true:
                return ServiceErrorResponse.Conflict(UsersErrors.LastSuperadmin);
        }

        user.SetSoftDeletableData();
        await _messageBus.PublishOnSaveAsync(UsersModule.Id, new UserDeleted(user.Id), ct);

        await _db.SaveChangesAsync(ct);
        await _cacheService.RemoveAsync(UsersConstant.Cache.UserKey(user.Id), ct);
        await _cacheService.RemoveAsync(UsersConstant.Cache.UserIdKey(user.AuthId), ct);

        return new ServiceSuccessResponse();
    }
}

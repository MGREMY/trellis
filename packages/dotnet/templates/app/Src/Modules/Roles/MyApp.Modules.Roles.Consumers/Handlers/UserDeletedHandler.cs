using MGremy.Platform.Caching.Abstractions;
using MGremy.Platform.Messaging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.Models;
using MyApp.Modules.Roles.Contracts;
using MyApp.Modules.Roles.Services;
using MyApp.Modules.Users.Contracts;

namespace MyApp.Modules.Roles.Consumers.Handlers;

/// <summary>
///     Takes back the roles of a deleted user.
/// </summary>
internal sealed class UserDeletedHandler : IMessageHandler<UserDeleted>
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;

    public UserDeletedHandler(AppDbContext db, [FromKeyedServices(RolesModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _cacheService = cacheService;
    }

    public async Task HandleAsync(UserDeleted message, CancellationToken ct)
    {
        await _db.UserRoles
            .Where(x => x.UserId == message.UserId)
            .ExecuteDeleteAsync(ct);
        await _cacheService.RemoveAsync(RolesConstant.Cache.UserPermissionsKey(message.UserId), ct);
    }
}

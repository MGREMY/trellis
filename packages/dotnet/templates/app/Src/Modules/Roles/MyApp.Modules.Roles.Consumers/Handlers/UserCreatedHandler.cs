using MGremy.Platform.Caching.Abstractions;
using MGremy.Platform.Messaging.Abstractions;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Models;
using MyApp.Domain.Specifications.RoleSpecifications;
using MyApp.Modules.Roles.Contracts;
using MyApp.Modules.Roles.Services;
using MyApp.Modules.Users.Contracts;

namespace MyApp.Modules.Roles.Consumers.Handlers;

/// <summary>
///     Gives the superadmin role to the first user: nobody could give a role otherwise.
/// </summary>
internal sealed class UserCreatedHandler : IMessageHandler<UserCreated>
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;

    public UserCreatedHandler(AppDbContext db, [FromKeyedServices(RolesModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _cacheService = cacheService;
    }

    public async Task HandleAsync(UserCreated message, CancellationToken ct)
    {
        var role = await _db.Roles
            .Spec(new RoleHasNameSpec(ModelConstant.SuperadminRole))
            .SingleAsync(ct);

        if (await _db.UserRoles.AnyAsync(x => x.RoleId == role.Id, ct))
            return;

        _db.UserRoles.Add(new UserRole { UserId = message.UserId, RoleId = role.Id });
        // Checks the version of the role: of two first users, the second one fails, is tried again and finds the first
        _db.Entry(role).Property(x => x.Name).IsModified = true;

        await _db.SaveChangesAsync(ct);
        await _cacheService.RemoveAsync(RolesConstant.Cache.UserPermissionsKey(message.UserId), ct);
    }
}

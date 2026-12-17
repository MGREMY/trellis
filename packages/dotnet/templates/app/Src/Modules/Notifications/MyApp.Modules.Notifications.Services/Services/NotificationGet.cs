using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models;
using MyApp.Domain.Specifications.NotificationSpecifications;
using MyApp.Modules.Notifications.Abstractions.Responses;
using MyApp.Modules.Notifications.Abstractions.Services;
using MyApp.Modules.Notifications.Contracts;
using MyApp.Modules.Notifications.Services.ServiceProjections;

namespace MyApp.Modules.Notifications.Services.Services;

internal sealed class NotificationGet : INotificationGet
{
    private readonly ICurrentActor _currentActor;
    private readonly AppDbContext _db;
    private readonly IModuleState _moduleState;

    public NotificationGet(AppDbContext db, ICurrentActor currentActor, IModuleState moduleState)
    {
        _db = db;
        _currentActor = currentActor;
        _moduleState = moduleState;
    }

    public async Task<ServiceResponse<NotificationServiceResponse[]>> ExecuteAsync(
        INotificationGet.Request query,
        CancellationToken ct = default)
    {
        if (await _currentActor.GetAsync(ct) is not UserActor user)
            return ServiceErrorResponse.Forbidden(NotificationsErrors.UserRequired);

        // The front has nothing to show the notifications of an inactive module with
        var activeModules = _moduleState.ActiveModules.Select(x => x.Id).ToArray();

        return await _db.Notifications
            .Spec(new NotificationHasUserIdSpec(user.UserId))
            .Where(x => activeModules.Contains(x.Module))
            .OrderByDescending(x => x.CreatedAt)
            .Take(query.Take)
            .Select(NotificationProjection.ToNotificationServiceResponse)
            .ToArrayAsync(ct);
    }
}

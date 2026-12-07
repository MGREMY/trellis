using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Notifications;
using Sandbox.Notifications.Abstractions;
using Sandbox.Notifications.Contracts;

namespace Sandbox.Notifications.Services;

internal sealed class NotificationList : INotificationList
{
    private readonly AppDbContext _db;
    private readonly ICurrentActor _actor;
    private readonly IModuleState _modules;

    public NotificationList(
        AppDbContext db,
        ICurrentActor actor,
        IModuleState modules)
    {
        _db = db;
        _actor = actor;
        _modules = modules;
    }

    public async Task<ServiceResponse<NotificationServiceResponse[]>> ExecuteAsync(
        INotificationList.Request query,
        CancellationToken ct = default)
    {
        if (await _actor.GetAsync(ct) is not UserActor user) return ServiceErrorResponse.Forbidden(NotificationsErrors.UserRequired);

        var active = _modules.ActiveModules.Select(x => x.Id).ToArray();
        var notifications = await _db.Notifications
            .AsNoTracking()
            .Where(x => x.UserId == user.UserId && active.Contains(x.Module))
            .OrderByDescending(x => x.CreatedAt)
            .Take(query.Limit)
            .ToArrayAsync(ct);

        return notifications
            .Select(x => new NotificationServiceResponse(
                new NotificationEnvelope(x.Id, x.Module, x.Type, x.Payload, x.CreatedAt, Persistent: true),
                x.ReadAt is not null))
            .ToArray();
    }
}

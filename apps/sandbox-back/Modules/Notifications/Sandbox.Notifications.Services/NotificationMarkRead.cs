using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Notifications;
using Sandbox.Notifications.Abstractions;
using Sandbox.Notifications.Contracts;

namespace Sandbox.Notifications.Services;

internal sealed class NotificationMarkRead : INotificationMarkRead
{
    private readonly AppDbContext _db;
    private readonly ICurrentActor _actor;
    private readonly TimeProvider _time;

    public NotificationMarkRead(
        AppDbContext db,
        ICurrentActor actor,
        TimeProvider time)
    {
        _db = db;
        _actor = actor;
        _time = time;
    }

    public async Task<ServiceResponse> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        if (await _actor.GetAsync(ct) is not UserActor user) return ServiceErrorResponse.Forbidden(NotificationsErrors.UserRequired);

        if (await _db.Notifications.FindAsync([query, user.UserId], ct) is not { } notification)
            return ServiceErrorResponse.NotFound(NotificationsErrors.NotFound);

        notification.ReadAt ??= _time.GetUtcNow();
        await _db.SaveChangesAsync(ct);

        return new ServiceSuccessResponse();
    }
}

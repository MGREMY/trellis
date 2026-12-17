using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models;
using MyApp.Domain.Specifications.NotificationSpecifications;
using MyApp.Modules.Notifications.Abstractions.Services;
using MyApp.Modules.Notifications.Contracts;

namespace MyApp.Modules.Notifications.Services.Services;

internal sealed class NotificationMarkRead : INotificationMarkRead
{
    private readonly ICurrentActor _currentActor;
    private readonly AppDbContext _db;

    public NotificationMarkRead(AppDbContext db, ICurrentActor currentActor)
    {
        _db = db;
        _currentActor = currentActor;
    }

    public async Task<ServiceResponse> ExecuteAsync(Guid id, CancellationToken ct = default)
    {
        if (await _currentActor.GetAsync(ct) is not UserActor user)
            return ServiceErrorResponse.Forbidden(NotificationsErrors.UserRequired);

        var notification = await _db.Notifications
            .Spec(new NotificationHasUserIdSpec(user.UserId))
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (notification is null)
            return ServiceErrorResponse.NotFound(NotificationsErrors.NotFound);

        // Read again: the first date is kept
        notification.ReadAt ??= DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);

        return new ServiceSuccessResponse();
    }
}

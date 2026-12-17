using MGremy.Platform.Messaging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MyApp.Domain.Models;
using MyApp.Modules.Notifications.Contracts;

namespace MyApp.Modules.Notifications.Consumers.Handlers;

/// <summary>
///     Deletes the notifications read before the retention. The unread ones are kept.
/// </summary>
internal sealed class PurgeNotificationsHandler : IMessageHandler<PurgeNotifications>
{
    private readonly AppDbContext _db;
    private readonly IOptions<NotificationsOption> _options;

    public PurgeNotificationsHandler(AppDbContext db, IOptions<NotificationsOption> options)
    {
        _db = db;
        _options = options;
    }

    public async Task HandleAsync(PurgeNotifications message, CancellationToken ct)
    {
        var limit = DateTimeOffset.UtcNow - _options.Value.Retention;

        await _db.Notifications
            .Where(x => x.ReadAt < limit)
            .ExecuteDeleteAsync(ct);
    }
}

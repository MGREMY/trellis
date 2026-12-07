using MGremy.Platform.Abstractions.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sandbox.Domain;
using Sandbox.Domain.Notifications;
using Sandbox.Notifications.Abstractions;
using Sandbox.Notifications.Contracts;

namespace Sandbox.Notifications.Consumers;

internal sealed class PurgeNotificationsHandler : IMessageHandler<PurgeNotifications>
{
    private readonly AppDbContext _db;
    private readonly IOptions<NotificationsOption> _options;
    private readonly TimeProvider _time;

    public PurgeNotificationsHandler(
        AppDbContext db,
        IOptions<NotificationsOption> options,
        TimeProvider time)
    {
        _db = db;
        _options = options;
        _time = time;
    }

    public async Task HandleAsync(PurgeNotifications message, CancellationToken ct)
    {
        var limit = _time.GetUtcNow() - _options.Value.Retention;
        await _db.Notifications.Where(x => x.ReadAt < limit).ExecuteDeleteAsync(ct);
    }
}

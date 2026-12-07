using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Abstractions.Realtime;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Sandbox.Domain;
using Sandbox.Domain.Notifications;
using Sandbox.Notifications.Abstractions;
using Sandbox.Notifications.Contracts;
using System.Text.Json;

namespace Sandbox.Notifications.Consumers;

internal sealed class SendNotificationHandler : IMessageHandler<SendNotification>
{
    private readonly AppDbContext _db;
    private readonly IRealtimeSignal _signal;
    private readonly ILogger<SendNotificationHandler> _logger;

    public SendNotificationHandler(
        AppDbContext db,
        IRealtimeSignal signal,
        ILogger<SendNotificationHandler> logger)
    {
        _db = db;
        _signal = signal;
        _logger = logger;
    }

    public async Task HandleAsync(SendNotification message, CancellationToken ct)
    {
        if (message.Persistent)
        {
            _db.Notifications.AddRange(message.UserIds.Select(userId => new Notification
            {
                Id = message.Id,
                UserId = userId,
                Module = message.Module,
                Type = message.Type,
                Payload = message.Payload,
                CreatedAt = message.CreatedAt,
            }));
            await _db.SaveChangesAsync(ct);
        }

        var envelope = new NotificationEnvelope(
            message.Id, message.Module, message.Type, message.Payload, message.CreatedAt, message.Persistent);
        try
        {
            await _signal.PublishAsync(
                NotificationSignal.Channel,
                JsonSerializer.Serialize(new NotificationSignal(message.UserIds, envelope), JsonSerializerOptions.Web),
                ct);
        }
        catch (Exception exception)
        {
            // Stored, so shown at the next load of the front: not worth losing it because the push failed
            _logger.LogWarning(exception, "The notification {NotificationId} could not be pushed", message.Id);
        }
    }
}

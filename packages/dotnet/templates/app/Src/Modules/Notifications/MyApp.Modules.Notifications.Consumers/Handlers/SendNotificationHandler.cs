using System.Text.Json;
using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Realtime.Abstractions;
using Microsoft.Extensions.Logging;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Models;
using MyApp.Modules.Notifications.Abstractions.Responses;
using MyApp.Modules.Notifications.Abstractions.Signals;
using MyApp.Modules.Notifications.Contracts;

namespace MyApp.Modules.Notifications.Consumers.Handlers;

/// <summary>
///     Stores a notification for each of its users, then signals it to the APIs, which push it.
/// </summary>
internal sealed class SendNotificationHandler : IMessageHandler<SendNotification>
{
    private readonly AppDbContext _db;
    private readonly ILogger<SendNotificationHandler> _logger;
    private readonly IRealtimeSignal _realtimeSignal;

    public SendNotificationHandler(
        AppDbContext db,
        IRealtimeSignal realtimeSignal,
        ILogger<SendNotificationHandler> logger)
    {
        _db = db;
        _realtimeSignal = realtimeSignal;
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
                CreatedAt = message.CreatedAt
            }));

            await _db.SaveChangesAsync(ct);
        }

        var signal = new NotificationSignal(
            message.UserIds,
            new NotificationServiceResponse
            {
                Id = message.Id,
                Module = message.Module,
                Type = message.Type,
                Payload = message.Payload,
                CreatedAt = message.CreatedAt,
                Persistent = message.Persistent,
                IsRead = false
            });

        try
        {
            await _realtimeSignal.PublishAsync(
                channel: NotificationSignal.Channel,
                payload: JsonSerializer.Serialize(signal, JsonSerializerOptions.Web),
                ct: ct);
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            // Not worth losing the stored notification: the front shows it the next time it loads the list
            _logger.LogWarning(e, "Notification {NotificationId} not pushed: the signal failed", message.Id);
        }
    }
}

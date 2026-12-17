using System.Text.Json;
using MGremy.Platform.Messaging.Abstractions;
using MyApp.Modules.Notifications.Abstractions.Services;
using MyApp.Modules.Notifications.Contracts;

namespace MyApp.Modules.Notifications.Services.Services;

internal sealed class NotificationPublisher : INotificationPublisher
{
    private readonly IMessageBus _messageBus;

    public NotificationPublisher(IMessageBus messageBus)
    {
        _messageBus = messageBus;
    }

    public Task PublishToUserAsync(
        Guid userId,
        string module,
        string type,
        object payload,
        bool persistent = true,
        CancellationToken ct = default)
    {
        return PublishToUsersAsync([userId], module, type, payload, persistent, ct);
    }

    public async Task PublishToUsersAsync(
        IEnumerable<Guid> userIds,
        string module,
        string type,
        object payload,
        bool persistent = true,
        CancellationToken ct = default)
    {
        var recipientIds = userIds.Distinct().ToArray();

        if (recipientIds is [])
            return;

        var notification = new SendNotification(
            Guid.CreateVersion7(),
            recipientIds,
            module,
            type,
            JsonSerializer.SerializeToElement(payload, JsonSerializerOptions.Web),
            DateTimeOffset.UtcNow,
            persistent);

        await _messageBus.SendOnSaveAsync(NotificationsModule.Id, notification, ct);
    }
}

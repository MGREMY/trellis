using MGremy.Platform.Abstractions.Messaging;
using Sandbox.Notifications.Abstractions;
using Sandbox.Notifications.Contracts;
using System.Text.Json;

namespace Sandbox.Notifications.Services;

internal sealed class NotificationPublisher : INotificationPublisher
{
    private readonly IMessageBus _bus;
    private readonly TimeProvider _time;

    public NotificationPublisher(IMessageBus bus, TimeProvider time)
    {
        _bus = bus;
        _time = time;
    }

    public Task PublishToUserAsync(
        Guid userId, string module, string type, object payload, bool persistent = true, CancellationToken ct = default)
    {
        return PublishToUsersAsync([userId], module, type, payload, persistent, ct);
    }

    public async Task PublishToUsersAsync(
        IReadOnlyCollection<Guid> userIds, string module, string type, object payload, bool persistent = true, CancellationToken ct = default)
    {
        if (userIds.Count == 0) return;

        await _bus.SendAsync(
            new SendNotification(
                Guid.CreateVersion7(),
                userIds.Distinct().ToArray(),
                module,
                type,
                JsonSerializer.SerializeToElement(payload, payload.GetType(), JsonSerializerOptions.Web),
                _time.GetUtcNow(),
                persistent),
            ct);
    }
}

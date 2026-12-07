using Sandbox.Notifications.Abstractions;
using System.Text.Json;

namespace Sandbox.Notifications.Endpoints;

/// <param name="Payload">What the module that published it needs to show it.</param>
/// <param name="Persistent">False for one that was only pushed, and is not in the list.</param>
public sealed record NotificationApiResponse(
    Guid Id,
    string Module,
    string Type,
    JsonElement Payload,
    DateTimeOffset CreatedAt,
    bool Persistent,
    bool IsRead)
{
    internal static NotificationApiResponse From(NotificationServiceResponse notification)
    {
        return From(notification.Envelope, notification.IsRead);
    }

    internal static NotificationApiResponse From(NotificationEnvelope envelope, bool isRead)
    {
        return new NotificationApiResponse(
            envelope.Id, envelope.Module, envelope.Type, envelope.Payload, envelope.CreatedAt, envelope.Persistent, isRead);
    }
}

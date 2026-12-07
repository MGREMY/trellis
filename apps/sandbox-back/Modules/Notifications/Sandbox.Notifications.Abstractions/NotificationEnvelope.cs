using System.Text.Json;

namespace Sandbox.Notifications.Abstractions;

/// <summary>A notification as the front receives it: data, never a text to display.</summary>
public sealed record NotificationEnvelope(
    Guid Id,
    string Module,
    string Type,
    JsonElement Payload,
    DateTimeOffset CreatedAt,
    bool Persistent);

using System.Text.Json;

namespace Sandbox.Notifications.Contracts;

/// <summary>Command: stores a notification (unless it is not persistent) and pushes it to its users.</summary>
public sealed record SendNotification(
    Guid Id,
    IReadOnlyCollection<Guid> UserIds,
    string Module,
    string Type,
    JsonElement Payload,
    DateTimeOffset CreatedAt,
    bool Persistent);

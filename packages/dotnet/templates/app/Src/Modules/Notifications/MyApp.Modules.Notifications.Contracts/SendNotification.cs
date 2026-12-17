using System.Text.Json;

namespace MyApp.Modules.Notifications.Contracts;

/// <summary>Command: stores a notification, unless it is not persistent, and pushes it to its users.</summary>
public sealed record SendNotification(
    Guid Id,
    IReadOnlyList<Guid> UserIds,
    string Module,
    string Type,
    JsonElement Payload,
    DateTimeOffset CreatedAt,
    bool Persistent);

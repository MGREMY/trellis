using System.Text.Json;

namespace MyApp.Modules.Notifications.Abstractions.Responses;

public sealed record NotificationServiceResponse
{
    public required Guid Id { get; init; }
    public required string Module { get; init; }
    public required string Type { get; init; }
    public required JsonElement Payload { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary><c>false</c> for a technical event: pushed once, never stored.</summary>
    public required bool Persistent { get; init; }

    public required bool IsRead { get; init; }
}

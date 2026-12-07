namespace Sandbox.Notifications.Abstractions;

/// <summary>What the Worker tells every API once a notification is ready: each one pushes it to its connected users.</summary>
public sealed record NotificationSignal(IReadOnlyCollection<Guid> UserIds, NotificationEnvelope Envelope)
{
    public const string Channel = "notifications";
}

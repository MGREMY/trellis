namespace Sandbox.Notifications.Abstractions;

public sealed record NotificationServiceResponse(NotificationEnvelope Envelope, bool IsRead);

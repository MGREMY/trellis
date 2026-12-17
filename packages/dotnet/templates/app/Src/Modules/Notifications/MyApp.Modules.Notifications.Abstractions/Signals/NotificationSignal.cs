using MyApp.Modules.Notifications.Abstractions.Responses;
using MyApp.Modules.Notifications.Contracts;

namespace MyApp.Modules.Notifications.Abstractions.Signals;

/// <summary>
///     Tells every API that a notification was sent: each one pushes it to the users connected to it.
/// </summary>
public sealed record NotificationSignal(IReadOnlyList<Guid> UserIds, NotificationServiceResponse Notification)
{
    public const string Channel = $"{NotificationsModule.Id}.notification-sent";
}

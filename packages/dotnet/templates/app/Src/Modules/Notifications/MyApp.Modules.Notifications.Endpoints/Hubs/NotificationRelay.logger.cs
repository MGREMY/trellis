using Microsoft.Extensions.Logging;

namespace MyApp.Modules.Notifications.Endpoints.Hubs;

internal sealed partial class NotificationRelay
{
    [LoggerMessage(LogLevel.Warning, "Notifications not pushed: the subscription to the signals failed, trying again")]
    partial void LogSubscriptionFailed(Exception exception);
}

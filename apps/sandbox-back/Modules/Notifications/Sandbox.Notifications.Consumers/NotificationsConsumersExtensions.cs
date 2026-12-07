using MGremy.Platform.Abstractions.Messaging;
using Sandbox.Notifications.Contracts;

namespace Sandbox.Notifications.Consumers;

public static class NotificationsConsumersExtensions
{
    extension(IConsumersBuilder consumers)
    {
        public IConsumersBuilder AddNotificationsConsumers()
        {
            return consumers
                .Handle<SendNotification, SendNotificationHandler>()
                .Handle<PurgeNotifications, PurgeNotificationsHandler>()
                .Schedule<PurgeNotifications>("0 3 * * *");
        }
    }
}

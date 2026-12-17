using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Messaging.Abstractions.Extensions;
using MGremy.Platform.Scheduling.Abstractions.Extensions;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Modules.Notifications.Consumers.Handlers;
using MyApp.Modules.Notifications.Contracts;

namespace MyApp.Modules.Notifications.Consumers.Extensions;

public static class Extension
{
    extension(IModuleBuilder notifications)
    {
        /// <summary>Register the handlers of the messages the module receives, and the ones it sends on a schedule.</summary>
        public IModuleBuilder AddNotificationsConsumers()
        {
            notifications.Services
                .AddOptions<NotificationsOption>()
                .Bind(notifications.Configuration)
                .Validate(
                    x => x.Retention > TimeSpan.Zero,
                    $"{notifications.Configuration.Path}:{nameof(NotificationsOption.Retention)} must be positive")
                .ValidateOnStart();

            return notifications
                .AddConsumers(consumers => consumers
                    .Handle<SendNotification, SendNotificationHandler>(NotificationsModule.Id)
                    .Handle<PurgeNotifications, PurgeNotificationsHandler>(NotificationsModule.Id))
                .AddSchedules(schedules => schedules.Send<PurgeNotifications>("0 3 * * *"));
        }
    }
}

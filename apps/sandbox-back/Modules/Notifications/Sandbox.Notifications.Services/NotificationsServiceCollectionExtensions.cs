using MGremy.Platform.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain.Notifications;
using Sandbox.Notifications.Abstractions;

namespace Sandbox.Notifications.Services;

public static class NotificationsServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddNotificationsServices(IConfigurationSection configuration)
        {
            services
                .AddOptions<NotificationsOption>()
                .Bind(configuration)
                .Validate(x => x.Retention > TimeSpan.Zero, $"{configuration.Path}:{nameof(NotificationsOption.Retention)} must be positive.")
                .ValidateOnStart();

            return services
                .AddModuleOwnership<Notification>()
                .AddScoped<INotificationPublisher, NotificationPublisher>()
                .AddScoped<INotificationList, NotificationList>()
                .AddScoped<INotificationMarkRead, NotificationMarkRead>();
        }
    }
}

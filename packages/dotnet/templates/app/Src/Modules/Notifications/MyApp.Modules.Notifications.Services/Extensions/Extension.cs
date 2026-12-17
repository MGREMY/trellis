using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Modules.Notifications.Abstractions.Services;
using MyApp.Modules.Notifications.Services.Services;

namespace MyApp.Modules.Notifications.Services.Extensions;

public static class Extension
{
    extension(IModuleBuilder notifications)
    {
        /// <summary>Register the use cases of the module.</summary>
        public IModuleBuilder AddNotifications()
        {
            notifications.Services
                .AddScoped<INotificationGet, NotificationGet>()
                .AddScoped<INotificationMarkRead, NotificationMarkRead>()
                .AddScoped<INotificationPublisher, NotificationPublisher>();

            return notifications;
        }
    }
}

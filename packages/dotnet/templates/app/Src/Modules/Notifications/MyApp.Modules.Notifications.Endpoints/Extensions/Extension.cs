using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.AspNetCore.Modules;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Modules.Notifications.Endpoints.Endpoints;
using MyApp.Modules.Notifications.Endpoints.Hubs;

namespace MyApp.Modules.Notifications.Endpoints.Extensions;

public static class Extension
{
    extension(IModuleBuilder notifications)
    {
        /// <summary>Register what pushes the notifications to the browsers connected to this API.</summary>
        public IModuleBuilder AddNotificationsHub()
        {
            notifications.Services.AddSignalR();
            notifications.Services.AddHostedService<NotificationRelay>();

            return notifications;
        }
    }

    extension(ModuleEndpointRouteBuilder notifications)
    {
        /// <summary>Map the endpoints of the module, under <c>/notifications</c>.</summary>
        public void MapNotifications()
        {
            notifications.MapNotificationV1();
        }
    }
}

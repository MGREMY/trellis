using MGremy.Platform.Modules.Extensions;
using MyApp.Host.Worker.Extension.Configuration;
using MyApp.Modules.Notifications.Abstractions;
using MyApp.Modules.Notifications.Consumers.Extensions;
using MyApp.Modules.Notifications.Services.Extensions;
using MyApp.Modules.Roles.Abstractions;
using MyApp.Modules.Roles.Consumers.Extensions;
using MyApp.Modules.Roles.Services.Extensions;
using MyApp.Modules.Users.Abstractions;
using MyApp.Modules.Users.Services.Extensions;
using ServiceDefaults;

var builder = Host.CreateApplicationBuilder(args);

builder
    .AddServiceDefaults()
    .AddAppOptions()
    .AddAppPersistence()
    .AddAppCaching()
    .AddAppMessaging()
    .AddAppRealtime()
    .AddAppScheduling()
    .AddAppTelemetry();

// The same modules as the API
builder.AddModules(modules => modules
    .Core<UsersModuleDefinition>(users => users.AddUsers())
    .Core<RolesModuleDefinition>(roles => roles.AddRoles().AddRolesConsumers())
    .Core<NotificationsModuleDefinition>(notifications => notifications
        .AddNotifications()
        .AddNotificationsConsumers()));

builder.Build().Run();

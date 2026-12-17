using MGremy.Platform.AspNetCore.Modules.Extensions;
using MyApp.Host.Api.Extension.Configuration;
using MyApp.Modules.Notifications.Abstractions;
using MyApp.Modules.Notifications.Endpoints.Extensions;
using MyApp.Modules.Notifications.Services.Extensions;
using MyApp.Modules.Roles.Abstractions;
using MyApp.Modules.Roles.Endpoints.Extensions;
using MyApp.Modules.Roles.Services.Extensions;
using MyApp.Modules.Users.Abstractions;
using MyApp.Modules.Users.Endpoints.Extensions;
using MyApp.Modules.Users.Services.Extensions;
using ServiceDefaults.Http;

var builder = WebApplication.CreateBuilder(args);

builder
    .AddHttpServiceDefaults()
    .AddAppOptions()
    .AddAppForwardedHeaders()
    .AddAppExceptionHandlers()
    .AddAppAuthentication()
    .AddAppValidation()
    .AddAppPersistence()
    .AddAppCaching()
    .AddAppMessaging()
    .AddAppRealtime()
    .AddAppHealthChecks()
    .AddAppOpenApi();

builder.AddModules(modules => modules
    .Core<UsersModuleDefinition>(users => users.AddUsers(), endpoints => endpoints.MapUsers())
    .Core<RolesModuleDefinition>(roles => roles.AddRoles(), endpoints => endpoints.MapRoles())
    .Core<NotificationsModuleDefinition>(
        notifications => notifications.AddNotifications().AddNotificationsHub(),
        endpoints => endpoints.MapNotifications()));

var app = builder.Build();

app
    .UseAppForwardedHeaders()
    // Exception handling, authentication, authorization, then the endpoints of the active modules
    .UseModules()
    .UseAppOpenApi()
    .MapDefaultEndpoint();

app.Run();

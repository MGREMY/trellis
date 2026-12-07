using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Modules;
using MGremy.Platform.Caching;
using MGremy.Platform.Messaging.Brighter;
using MGremy.Platform.Realtime.Redis;
using Sandbox.Blogs.Abstractions;
using Sandbox.Blogs.Endpoints;
using Sandbox.Blogs.Services;
using Sandbox.Common.Http;
using Sandbox.Domain;
using Sandbox.Host.Api;
using Sandbox.Host.Api.Extension;
using Sandbox.Notifications.Abstractions;
using Sandbox.Notifications.Endpoints;
using Sandbox.Notifications.Services;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Endpoints;
using Sandbox.Posts.Services;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Endpoints;
using Sandbox.Roles.Services;
using Sandbox.ServiceDefaults;
using Sandbox.ServiceDefaults.Extension;
using Sandbox.ServiceDefaults.Http;
using Sandbox.Users.Abstractions;
using Sandbox.Users.Endpoints;
using Sandbox.Users.Services;

var builder = WebApplication.CreateBuilder(args);
var option = builder.Configuration.GetRequired<ApiOption>(ApiOption.SectionKey, ApiOption.RequiredKeys);

builder.AddHttpServiceDefaults();

builder.Services
    .AddPersistence(option.Database.ConnectionString)
    .AddMessageBus<AppDbContext>()
    .AddRedisCaching(option.Cache.ConnectionString)
    .AddRedisRealtimeSignal(option.Cache.ConnectionString)
    .AddPagination()
    .AddHttpContextAccessor()
    .AddScoped<ICurrentUser, CurrentUser>()
    .AddSingleton(TimeProvider.System);

builder.Services
    .AddHealthChecks()
    .AddNpgSql(option.Database.ConnectionString, name: "postgresql")
    .AddRedis(option.Cache.ConnectionString, name: "redis");

builder
    .AddAppForwardedHeaders(option.ForwardedHeaders)
    .AddAppAuthentication(option.Auth)
    .AddAppOpenApi(option.Auth);

// The same modules as the Worker, which has their consumers
builder.AddModules(modules => modules
    .Core<UsersModuleDefinition>((s, _) => s.AddUsersServices(), e => e.MapUsersEndpoints())
    .Core<RolesModuleDefinition>((s, _) => s.AddRolesServices(), e => e.MapRolesEndpoints())
    .Core<NotificationsModuleDefinition>(
        (s, configuration) => s.AddNotificationsServices(configuration).AddNotificationsHub(),
        e => e.MapNotificationsEndpoints())
    .Module<BlogsModuleDefinition>((s, _) => s.AddBlogsServices(), e => e.MapBlogsEndpoints())
    .Module<PostsModuleDefinition>((s, configuration) => s.AddPostsServices(configuration), e => e.MapPostsEndpoints()));

var app = builder.Build();

app.UseForwardedHeaders();
app.UseModules();
app.MapDefaultEndpoint(ServiceDefaultConstant.HealthEndpointPath, ServiceDefaultConstant.AliveEndpointPath);
app.MapAppOpenApi();

app.Run();

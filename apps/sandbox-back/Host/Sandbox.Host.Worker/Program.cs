using MGremy.Platform.Caching;
using MGremy.Platform.Messaging.Brighter;
using MGremy.Platform.Modules;
using MGremy.Platform.Realtime.Redis;
using MGremy.Platform.Scheduling.Quartz;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sandbox.Blogs.Abstractions;
using Sandbox.Blogs.Services;
using Sandbox.Domain;
using Sandbox.Host.Worker;
using Sandbox.Notifications.Abstractions;
using Sandbox.Notifications.Consumers;
using Sandbox.Notifications.Services;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Consumers;
using Sandbox.Posts.Services;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Consumers;
using Sandbox.Roles.Services;
using Sandbox.ServiceDefaults;
using Sandbox.ServiceDefaults.Extension;
using Sandbox.Users.Abstractions;
using Sandbox.Users.Services;

var builder = Host.CreateApplicationBuilder(args);
var option = builder.Configuration.GetRequired<WorkerOption>(WorkerOption.SectionKey, WorkerOption.RequiredKeys);

builder.AddServiceDefaults();

builder.Services
    .AddPersistence(option.Database.ConnectionString)
    .AddBrighterMessaging<AppDbContext>(option.Database.ConnectionString, option.MessageBroker.ConnectionString)
    .AddQuartzScheduling<AppDbContext>(option.Database.ConnectionString)
    .AddRedisCaching(option.Cache.ConnectionString)
    .AddRedisRealtimeSignal(option.Cache.ConnectionString)
    .AddSingleton(TimeProvider.System);

// The same modules as the API, which has their endpoints
builder.AddModules(modules => modules
    .Core<UsersModuleDefinition>((s, _) => s.AddUsersServices())
    .Core<RolesModuleDefinition>((s, _) => s.AddRolesServices(), c => c.AddRolesConsumers())
    .Core<NotificationsModuleDefinition>(
        (s, configuration) => s.AddNotificationsServices(configuration),
        c => c.AddNotificationsConsumers())
    .Module<BlogsModuleDefinition>((s, _) => s.AddBlogsServices())
    .Module<PostsModuleDefinition>((s, configuration) => s.AddPostsServices(configuration), c => c.AddPostsConsumers()));

builder.Build().Run();

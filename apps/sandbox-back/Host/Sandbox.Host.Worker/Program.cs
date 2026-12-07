using MGremy.Platform.Caching;
using MGremy.Platform.Messaging.Brighter;
using MGremy.Platform.Realtime.Redis;
using MGremy.Platform.Scheduling.Quartz;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sandbox.Domain;
using Sandbox.Host.Worker;
using Sandbox.ServiceDefaults;
using Sandbox.ServiceDefaults.Extension;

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

builder.AddWorkerModules();

builder.Build().Run();

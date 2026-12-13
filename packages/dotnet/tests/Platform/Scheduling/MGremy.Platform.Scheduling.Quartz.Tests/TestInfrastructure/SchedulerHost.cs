using System.Data.Common;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules.Extensions;
using MGremy.Platform.Scheduling.Abstractions;
using MGremy.Platform.Scheduling.Abstractions.Extensions;
using MGremy.Platform.Scheduling.Quartz.Extensions;
using MGremy.Platform.Scheduling.Quartz.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace MGremy.Platform.Scheduling.Quartz.Tests.TestInfrastructure;

/// <summary>
/// One Worker: the module <c>test</c> with the schedules it is given, in memory or in PostgreSQL. Two of them on one
/// database are two Workers.
/// </summary>
public sealed class SchedulerHost : IAsyncDisposable
{
    private readonly IHost _host;

    public IServiceProvider Services => _host.Services;

    private SchedulerHost(IHost host)
    {
        _host = host;
    }

    /// <param name="connectionString">The database of the schedules; <see langword="null" /> keeps them in memory.</param>
    public static SchedulerHost Create(string? connectionString, Recorder recorder, Action<IScheduleBuilder> schedules)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Modules:Test:Enabled"] = "true" });
        builder.Services.AddSingleton(recorder);

        if (connectionString is not null)
            builder.Services.AddSingleton<DbDataSource>(_ => NpgsqlDataSource.Create(connectionString));

        builder.Services.AddScheduling(s => s.UseQuartz(o =>
        {
            o.SchedulerName = QuartzDatabase.SchedulerName;
            o.Store = connectionString is null ? null : new PostgresQuartzStore();
        }));
        builder.AddModules(m => m.Module<TestDefinition>(module => module.AddSchedules(schedules)));

        return new SchedulerHost(builder.Build());
    }

    /// <summary>Schedules <typeparamref name="T" />, which records the actor it runs as.</summary>
    public static void Task<T>(IScheduleBuilder schedules, string cron)
    {
        schedules.Schedule<T>(cron, async (services, ct) =>
        {
            var actor = await services.GetRequiredService<ICurrentActor>().GetAsync(ct);
            services.GetRequiredService<Recorder>().Add(actor is SystemActor system ? system.Name : "not-system");
        });
    }

    public Task StartAsync(CancellationToken ct)
    {
        return _host.StartAsync(ct);
    }

    public Task StopAsync(CancellationToken ct)
    {
        return _host.StopAsync(ct);
    }

    public ValueTask DisposeAsync()
    {
        _host.Dispose();

        return ValueTask.CompletedTask;
    }
}

public sealed class TestDefinition : IModuleDefinition
{
    public string Id => "test";
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

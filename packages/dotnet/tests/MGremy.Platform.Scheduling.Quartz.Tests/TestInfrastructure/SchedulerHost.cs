using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Actors;
using MGremy.Platform.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Scheduling.Quartz.Tests.TestInfrastructure;

/// <summary>One Worker: a generic host with a recording bus and the schedules it is given. Two of them are two Workers.</summary>
public sealed class SchedulerHost : IAsyncDisposable
{
    private readonly IHost _host;

    private SchedulerHost(IHost host)
    {
        _host = host;
    }

    public static SchedulerHost Create(string connectionString, Recorder recorder, params ScheduleRegistration[] registrations)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddSingleton(recorder);
        builder.Services.AddScoped<ActorContext>();
        builder.Services.AddScoped<ICurrentActor>(sp => sp.GetRequiredService<ActorContext>());
        builder.Services.AddScoped<IMessageBus, RecordingBus>();
        builder.Services.AddDbContext<TestDbContext>(options => options.UseNpgsql(connectionString));
        foreach (var registration in registrations)
            builder.Services.AddSingleton(registration);
        builder.Services.AddQuartzScheduling<TestDbContext>(connectionString);

        return new SchedulerHost(builder.Build());
    }

    public static ScheduleRegistration Schedule(string jobName, string cron, Type? command = null)
    {
        return new ScheduleRegistration("test", command ?? typeof(Ping), jobName, cron);
    }

    public Task StartAsync(CancellationToken ct)
    {
        return _host.StartAsync(ct);
    }

    public async Task StopAsync(CancellationToken ct)
    {
        await _host.StopAsync(ct);
    }

    public async ValueTask DisposeAsync()
    {
        _host.Dispose();
        await Task.CompletedTask;
    }
}

public sealed class TestDbContext(DbContextOptions<TestDbContext> options, Recorder recorder) : DbContext(options)
{
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        recorder.Add("save");

        return await base.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>Records each command with the actor of the scope that sends it.</summary>
public sealed class RecordingBus(Recorder recorder, ICurrentActor actor) : IMessageBus
{
    public Task PublishAsync<T>(T message, CancellationToken ct = default)
        where T : class
    {
        return Task.CompletedTask;
    }

    public async Task SendAsync<T>(T command, CancellationToken ct = default)
        where T : class
    {
        var current = await actor.GetAsync(ct);
        var name = current is SystemActor system ? system.Name : "not-system";
        recorder.Add($"send:{typeof(T).Name}:{name}");
    }
}

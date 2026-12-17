using System.Collections.Concurrent;
using System.Diagnostics;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Messaging.Abstractions.Extensions;
using MGremy.Platform.Messaging.Extensions;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;
using MGremy.Platform.Messaging.Transport.RabbitMq.Extensions;
using MGremy.Platform.Modules.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Messaging.Transport.RabbitMq.Tests.TestInfrastructure;

/// <summary>
/// One Worker of an application, on the database and the virtual host of the test. Alpha publishes
/// <see cref="AlphaMessage" />, which beta and gamma handle; beta then publishes <see cref="BetaMessage" />, which alpha
/// handles. Two of them on the same database and broker are two Workers.
/// </summary>
public sealed class WorkerHost : IAsyncDisposable
{
    private readonly IHost _host;

    public IServiceProvider Services => _host.Services;

    public WorkerHost(string databaseConnectionString, string brokerConnectionString, Recorder recorder)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Modules:Alpha:Enabled"] = "true",
            ["Modules:Beta:Enabled"] = "true",
            ["Modules:Gamma:Enabled"] = "true"
        });
        builder.Services.AddSingleton(recorder);
        builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(databaseConnectionString));
        builder.Services.AddMessaging(m => m
            .UseEntityFrameworkCore<AppDbContext>()
            .UseRabbitMq(o => o.ConnectionString = brokerConnectionString)
            .AddConsumers(o =>
            {
                o.RetryDelay = TimeSpan.Zero;
                o.SendInterval = TimeSpan.FromMilliseconds(100);
            }));
        builder.AddModules(m => m
            .Module<AlphaDefinition>(a => a.AddConsumers(c => c.Handle<BetaMessage, AlphaHandler>(BetaDefinition.ModuleId)))
            .Module<BetaDefinition>(b => b.AddConsumers(c => c.Handle<AlphaMessage, BetaHandler>(AlphaDefinition.ModuleId)))
            .Module<GammaDefinition>(g => g.AddConsumers(c => c.Handle<AlphaMessage, GammaHandler>(AlphaDefinition.ModuleId))));

        _host = builder.Build();
    }

    /// <summary>Creates the tables of the application, the messaging ones included.</summary>
    public async Task CreateTablesAsync(CancellationToken ct)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync(ct);
    }

    public Task StartAsync(CancellationToken ct)
    {
        return _host.StartAsync(ct);
    }

    /// <summary>Publishes from alpha, as the given actor would in a request.</summary>
    public async Task PublishAsync(AlphaMessage message, Actor actor, CancellationToken ct)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ActorContext>().Set(actor);

        await scope.ServiceProvider.GetRequiredService<IMessageBus>().PublishAsync(AlphaDefinition.ModuleId, message, ct);
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync(CancellationToken.None);
        _host.Dispose();
    }
}

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddMessagingTables();
    }
}

public sealed record AlphaMessage(string Title);

public sealed record BetaMessage(string Title);

/// <summary>A handling: which handler, which message, as which actor and in which trace.</summary>
public sealed record Handling(string Handler, string Title, string Actor, ActivityTraceId? TraceId);

public sealed class Recorder
{
    public ConcurrentQueue<Handling> Handlings { get; } = new();

    public async Task AddAsync(string handler, string title, ICurrentActor actor, CancellationToken ct)
    {
        var description = await actor.GetAsync(ct) switch
        {
            UserActor user => $"user:{user.UserId}",
            SystemActor system => $"system:{system.Name}",
            AnonymousActor => "anonymous",
        };

        Handlings.Enqueue(new Handling(handler, title, description, Activity.Current?.TraceId));
    }
}

public sealed class BetaHandler(Recorder recorder, ICurrentActor actor, IMessageBus bus) : IMessageHandler<AlphaMessage>
{
    public async Task HandleAsync(AlphaMessage message, CancellationToken ct)
    {
        await recorder.AddAsync("beta", message.Title, actor, ct);
        await bus.PublishAsync(BetaDefinition.ModuleId, new BetaMessage(message.Title), ct);
    }
}

public sealed class GammaHandler(Recorder recorder, ICurrentActor actor) : IMessageHandler<AlphaMessage>
{
    public Task HandleAsync(AlphaMessage message, CancellationToken ct)
    {
        return recorder.AddAsync("gamma", message.Title, actor, ct);
    }
}

public sealed class AlphaHandler(Recorder recorder, ICurrentActor actor) : IMessageHandler<BetaMessage>
{
    public Task HandleAsync(BetaMessage message, CancellationToken ct)
    {
        return recorder.AddAsync("alpha", message.Title, actor, ct);
    }
}

public abstract class StubDefinition : IModuleDefinition
{
    public abstract string Id { get; }
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

public sealed class AlphaDefinition : StubDefinition
{
    public const string ModuleId = "alpha";

    public override string Id => ModuleId;
}

public sealed class BetaDefinition : StubDefinition
{
    public const string ModuleId = "beta";

    public override string Id => ModuleId;
}

public sealed class GammaDefinition : StubDefinition
{
    public const string ModuleId = "gamma";

    public override string Id => ModuleId;
}

using System.Collections.Concurrent;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Actors;
using MGremy.Platform.Modules;
using MGremy.Platform.TestModules.Samples;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;

/// <summary>What changes from one host to another.</summary>
public sealed record HostSetup
{
    /// <summary>The modules enabled, all declared.</summary>
    public string[] Enabled { get; init; } = ["Samples", "Alpha", "Beta"];

    public Script Script { get; init; } = new();

    public Dictionary<string, string?> Settings { get; init; } = [];

    /// <summary>False: the host does not even know the module declaring the messages. It can still handle them from another one.</summary>
    public bool DeclareSamples { get; init; } = true;

    public bool RemoteSamples { get; init; }

    public bool PooledDbContext { get; init; }

    public Action<DbContextOptionsBuilder> Database { get; init; } = _ => { };

    /// <summary>Configured after the messaging: an interceptor added here runs after the one of the package.</summary>
    public Action<DbContextOptionsBuilder> LateDatabase { get; init; } = _ => { };

    public bool RetryOnFailure { get; init; }
}

/// <summary>An API or a Worker, composed the way an application does it.</summary>
public sealed class MessagingHost : IAsyncDisposable
{
    private readonly LogRecorder _logs;
    private int _disposed;

    public IHost Host { get; }

    public Script Script { get; }

    public IReadOnlyCollection<string> Logs => _logs.Entries;

    private MessagingHost(IHost host, Script script, LogRecorder logs)
    {
        Host = host;
        Script = script;
        _logs = logs;
    }

    public static MessagingHost Api(string database, HostSetup? setup = null)
    {
        return Create(database, setup ?? new HostSetup(), x => x.AddMessageBus<AppDbContext>());
    }

    public static MessagingHost Worker(string database, string rabbitMq, HostSetup? setup = null)
    {
        return Create(database, setup ?? new HostSetup(), x => x.AddBrighterMessaging<AppDbContext>(database, rabbitMq));
    }

    public static MessagingHost InMemory(string database, HostSetup? setup = null)
    {
        return Create(database, setup ?? new HostSetup(), x => x.AddInMemoryMessaging<AppDbContext>(database));
    }

    /// <summary>Runs a unit of work in a scope, as a request does.</summary>
    public async Task RunAsync(Func<AppDbContext, IMessageBus, Task> work, Actor? actor = null)
    {
        await using var scope = Host.Services.CreateAsyncScope();
        if (actor is { } value) scope.ServiceProvider.GetRequiredService<ActorContext>().Set(value);

        await work(scope.ServiceProvider.GetRequiredService<AppDbContext>(), scope.ServiceProvider.GetRequiredService<IMessageBus>());
    }

    /// <summary>Publishes events and saves.</summary>
    public async Task PublishAsync(CancellationToken ct, params Guid[] ids)
    {
        await RunAsync(async (db, bus) =>
        {
            foreach (var id in ids)
                await bus.PublishAsync(new SampleMessage(id), ct);
            await db.SaveChangesAsync(ct);
        });
    }

    /// <summary>Stops the host, once: the test can do it before the environment does.</summary>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1) return;

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await Host.StopAsync(timeout.Token);
        Host.Dispose();
    }

    private static MessagingHost Create(string database, HostSetup setup, Action<IServiceCollection> messaging)
    {
        var logs = new LogRecorder();
        var builder = Microsoft.Extensions.Hosting.Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(setup.Enabled.ToDictionary(x => $"Modules:{x}:Enabled", string? (_) => "true"));
        builder.Configuration.AddInMemoryCollection(setup.Settings);
        builder.Logging.AddProvider(logs);
        builder.Services.AddSingleton(setup.Script);

        if (setup.PooledDbContext)
            builder.Services.AddDbContextPool<AppDbContext>(Configure, 1);
        else
            builder.Services.AddDbContext<AppDbContext>(Configure);

        // Before the modules, to prove that the order does not matter
        messaging(builder.Services);
        builder.Services.ConfigureDbContext<AppDbContext>(setup.LateDatabase);
        builder.AddModules(modules =>
        {
            modules
                .Module<AlphaDefinition>((_, _) => { }, c => { if (setup.DeclareSamples) c.Handle<SampleMessage, AlphaHandler>(); })
                .Module<BetaDefinition>((_, _) => { }, c => { if (setup.DeclareSamples) c.Handle<SampleMessage, BetaHandler>(); });

            if (setup.RemoteSamples)
                modules.Remote<SamplesModuleDefinition>((IServiceCollection _) => { });
            else if (setup.DeclareSamples)
                modules.Module<SamplesModuleDefinition>((_, _) => { }, c => c.Handle<PurgeSamples, PurgeHandler>());
        });

        return new MessagingHost(builder.Build(), setup.Script, logs);

        void Configure(DbContextOptionsBuilder options)
        {
            options.UseNpgsql(database, x => { if (setup.RetryOnFailure) x.EnableRetryOnFailure(); });
            setup.Database(options);
        }
    }

    private sealed class LogRecorder : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Enqueue($"{logLevel}: {formatter(state, exception)} {exception?.Message}");
        }

        public void Dispose()
        {
        }
    }
}

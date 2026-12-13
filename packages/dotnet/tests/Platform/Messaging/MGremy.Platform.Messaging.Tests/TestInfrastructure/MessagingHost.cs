using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Messaging.Abstractions.Extensions;
using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Abstractions.Transport;
using MGremy.Platform.Messaging.Extensions;
using MGremy.Platform.Modules.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Messaging.Tests.TestInfrastructure;

/// <summary>
/// One instance of an application on an outbox, an inbox and a broker in memory: the module alpha is active and handles
/// its <see cref="AlphaMessage" />, the module beta is disabled.
/// </summary>
public sealed class MessagingHost : IAsyncDisposable
{
    public const string Queue = "alpha.on.alpha.alpha-message";

    private readonly IHost _host;

    public FakeOutbox Outbox { get; } = new();

    public FakeInbox Inbox { get; } = new();

    public FakeTransport Transport { get; } = new();

    public Recorder Recorder { get; } = new();

    public IServiceProvider Services => _host.Services;

    public IHost Application => _host;

    /// <param name="option">Changes the options of the consumers; their retries do not wait by default.</param>
    /// <param name="timeProvider">The clock of the messaging; the one of the system by default.</param>
    public MessagingHost(Action<MessagingOption>? option = null, TimeProvider? timeProvider = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Modules:Alpha:Enabled"] = "true",
            ["Modules:Beta:Enabled"] = "false"
        });
        builder.Services.AddSingleton(Recorder);

        if (timeProvider is not null)
            builder.Services.AddSingleton(timeProvider);

        builder.Services.AddMessaging(m =>
        {
            m.Services.AddSingleton<IOutboxStore>(Outbox);
            m.Services.AddSingleton<IInboxStore>(Inbox);
            m.Services.AddSingleton<IMessageTransport>(Transport);
            m.AddConsumers(o =>
            {
                o.RetryDelay = TimeSpan.Zero;
                option?.Invoke(o);
            });
        });
        builder.AddModules(m => m
            .Module<AlphaDefinition>(a => a.AddConsumers(c => c.Handle<AlphaMessage, RecordingHandler>(AlphaDefinition.ModuleId)))
            .Module<BetaDefinition>(_ => { }));

        _host = builder.Build();
    }

    public Task StartAsync(CancellationToken ct)
    {
        return _host.StartAsync(ct);
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync(CancellationToken.None);
        _host.Dispose();
    }
}

public sealed class AlphaDefinition : IModuleDefinition
{
    public const string ModuleId = "alpha";

    public string Id => ModuleId;
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

public sealed class BetaDefinition : IModuleDefinition
{
    public const string ModuleId = "beta";

    public string Id => ModuleId;
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

/// <summary>A clock stopped at one instant.</summary>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

public static class Eventually
{
    /// <summary>Waits for something a background service does to be true.</summary>
    public static async Task ShouldBeTrueAsync(Func<bool> condition, CancellationToken ct)
    {
        for (var i = 0; i < 200 && !condition(); i++)
            await Task.Delay(25, ct);

        condition().ShouldBeTrue();
    }
}

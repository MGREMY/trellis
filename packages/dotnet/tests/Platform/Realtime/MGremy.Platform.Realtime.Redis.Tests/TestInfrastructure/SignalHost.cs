using System.Collections.Concurrent;
using MGremy.Platform.Realtime.Abstractions;
using MGremy.Platform.Realtime.Abstractions.Extensions;
using MGremy.Platform.Realtime.Redis.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MGremy.Platform.Realtime.Redis.Tests.TestInfrastructure;

/// <summary>One instance of an application, with its own connection to Redis. Two of them are two Workers.</summary>
public sealed class SignalHost : IAsyncDisposable
{
    private readonly IHost _host;

    public IRealtimeSignal Signal => _host.Services.GetRequiredService<IRealtimeSignal>();

    public IServiceProvider Services => _host.Services;

    public IHost Application => _host;

    public CapturedLogs Logs { get; }

    private SignalHost(IHost host, CapturedLogs logs)
    {
        _host = host;
        Logs = logs;
    }

    public static SignalHost Start(string redisConnectionString)
    {
        var logs = new CapturedLogs();
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Logging.AddProvider(logs);
        builder.Services.AddRealtime(r => r.UseRedis(o => o.ConnectionString = redisConnectionString));

        return new SignalHost(builder.Build(), logs);
    }

    public async ValueTask DisposeAsync()
    {
        _host.Dispose();
        await Task.CompletedTask;
    }
}

/// <summary>The errors logged by the instance.</summary>
public sealed class CapturedLogs : ILoggerProvider
{
    private readonly ConcurrentQueue<(LogLevel Level, string Message, Exception? Exception)> _entries = new();

    public IReadOnlyCollection<(LogLevel Level, string Message, Exception? Exception)> Entries => _entries;

    public ILogger CreateLogger(string categoryName)
    {
        return new Logger(_entries);
    }

    public void Dispose()
    {
    }

    private sealed class Logger(ConcurrentQueue<(LogLevel Level, string Message, Exception? Exception)> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            entries.Enqueue((logLevel, formatter(state, exception), exception));
        }
    }
}

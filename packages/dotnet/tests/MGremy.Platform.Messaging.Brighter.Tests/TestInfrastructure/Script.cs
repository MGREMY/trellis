using System.Collections.Concurrent;
using System.Diagnostics;
using MGremy.Platform.Abstractions.Actors;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;

/// <summary>What the handlers of a host do, and what they received.</summary>
public sealed class Script
{
    private readonly ConcurrentQueue<HandlerCall> _calls = new();

    public IReadOnlyList<HandlerCall> Calls => _calls.ToArray();

    /// <summary>The work of every handler, after the call is recorded.</summary>
    public Func<HandlerCall, Task> Work { get; set; } = _ => Task.CompletedTask;

    public async Task RunAsync(string handler, Guid id, IServiceProvider services)
    {
        var call = new HandlerCall(
            handler,
            id,
            InitiatedBy.Format(await services.GetRequiredService<ICurrentActor>().GetAsync()),
            Activity.Current?.TraceId.ToString(),
            services);
        _calls.Enqueue(call);

        await Work(call);
    }
}

public sealed record HandlerCall(string Handler, Guid Id, string Actor, string? TraceId, IServiceProvider Services)
{
    public AppDbContext Db => Services.GetRequiredService<AppDbContext>();
}

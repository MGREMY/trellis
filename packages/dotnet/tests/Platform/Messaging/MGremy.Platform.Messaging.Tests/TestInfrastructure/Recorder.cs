using System.Collections.Concurrent;
using System.Diagnostics;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Messaging.Abstractions;

namespace MGremy.Platform.Messaging.Tests.TestInfrastructure;

public sealed record AlphaMessage(string Title);

public sealed record AlphaCommand;

/// <summary>What a handling saw: the message, the actor (as <see cref="Describe" /> writes it), the handler and the trace.</summary>
public sealed record Handling(AlphaMessage Message, string Actor, RecordingHandler Handler, ActivityTraceId? TraceId);

/// <summary>Every handling of a test, and how many handlings still fail.</summary>
public sealed class Recorder
{
    private int _failures;

    public ConcurrentQueue<Handling> Handlings { get; } = new();

    public int Failures
    {
        get => _failures;
        set => _failures = value;
    }

    public static string Describe(Actor actor)
    {
        return actor switch
        {
            UserActor user => $"user:{user.UserId}",
            SystemActor system => $"system:{system.Name}",
            AnonymousActor => "anonymous",
        };
    }

    public bool TryFail()
    {
        return Interlocked.Decrement(ref _failures) >= 0;
    }
}

public sealed class RecordingHandler(Recorder recorder, ICurrentActor actor) : IMessageHandler<AlphaMessage>
{
    public async Task HandleAsync(AlphaMessage message, CancellationToken ct)
    {
        var current = await actor.GetAsync(ct);
        recorder.Handlings.Enqueue(new Handling(message, Recorder.Describe(current), this, Activity.Current?.TraceId));

        if (recorder.TryFail())
            throw new InvalidOperationException("The handler failed.");
    }
}

using System.Collections.Concurrent;
using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Abstractions.Storage;

namespace MGremy.Platform.Messaging.Tests.TestInfrastructure;

/// <summary>An outbox in memory, shared by every scope of the host.</summary>
public sealed class FakeOutbox : IOutboxStore
{
    /// <summary>Added to the save of the caller, which these tests never make.</summary>
    public ConcurrentQueue<OutgoingMessage> AddedToTheSave { get; } = new();

    /// <summary>Saved at once, on their own.</summary>
    public ConcurrentQueue<OutgoingMessage> Saved { get; } = new();

    /// <summary>Waiting to be sent: what a claim takes, oldest first.</summary>
    public ConcurrentQueue<OutgoingMessage> Pending { get; } = new();

    public ConcurrentQueue<Guid> Completed { get; } = new();

    public void Add(OutgoingMessage message)
    {
        AddedToTheSave.Enqueue(message);
    }

    public Task AddNowAsync(OutgoingMessage message, CancellationToken ct)
    {
        Saved.Enqueue(message);

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<OutgoingMessage>> ClaimAsync(int batchSize, DateTimeOffset claimedUntil, CancellationToken ct)
    {
        var claimed = new List<OutgoingMessage>();
        while (claimed.Count < batchSize && Pending.TryDequeue(out var message))
            claimed.Add(message);

        return Task.FromResult<IReadOnlyList<OutgoingMessage>>(claimed);
    }

    public Task CompleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        foreach (var id in ids)
            Completed.Enqueue(id);

        return Task.CompletedTask;
    }
}

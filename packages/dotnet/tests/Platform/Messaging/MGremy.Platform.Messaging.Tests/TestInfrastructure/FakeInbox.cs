using MGremy.Platform.Messaging.Abstractions.Storage;

namespace MGremy.Platform.Messaging.Tests.TestInfrastructure;

/// <summary>An inbox in memory: what a failed operation added is forgotten, as a rolled back transaction would.</summary>
public sealed class FakeInbox : IInboxStore
{
    private readonly Lock _lock = new();
    private readonly HashSet<(Guid, string)> _handled = [];
    private readonly AsyncLocal<HashSet<(Guid, string)>?> _pending = new();

    public List<DateTimeOffset> Cleaned { get; } = [];

    public async Task ExecuteAsync(Func<CancellationToken, Task> operation, CancellationToken ct)
    {
        var pending = new HashSet<(Guid, string)>();
        _pending.Value = pending;

        await operation(ct);

        lock (_lock)
            _handled.UnionWith(pending);
    }

    public Task<bool> TryAddAsync(Guid messageId, string queue, CancellationToken ct)
    {
        lock (_lock)
        {
            if (_handled.Contains((messageId, queue)))
                return Task.FromResult(false);
        }

        return Task.FromResult(_pending.Value!.Add((messageId, queue)));
    }

    public Task CleanAsync(DateTimeOffset handledBefore, CancellationToken ct)
    {
        lock (_lock)
            Cleaned.Add(handledBefore);

        return Task.CompletedTask;
    }
}

using System.Collections.Concurrent;

namespace MGremy.Platform.Scheduling.Quartz.Tests.TestInfrastructure;

/// <summary>The tasks run by every host of a test, in order, each as the name of the actor it ran as.</summary>
public sealed class Recorder
{
    private readonly ConcurrentQueue<string> _events = new();

    public IReadOnlyCollection<string> Events => _events;

    public void Add(string entry)
    {
        _events.Enqueue(entry);
    }

    public async Task<bool> WaitForAsync(int count, CancellationToken ct)
    {
        for (var i = 0; i < 300 && _events.Count < count; i++)
            await Task.Delay(50, ct);

        return _events.Count >= count;
    }
}

using System.Threading.Channels;

namespace MGremy.Platform.Realtime.Redis.Tests.TestInfrastructure;

/// <summary>What a subscription received, in order.</summary>
public sealed class Received
{
    private readonly Channel<string> _payloads = Channel.CreateUnbounded<string>();

    public Task Callback(string payload)
    {
        _payloads.Writer.TryWrite(payload);

        return Task.CompletedTask;
    }

    /// <summary>Waits for the next payload.</summary>
    public async Task<string> NextAsync(CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));

        return await _payloads.Reader.ReadAsync(timeout.Token);
    }

    /// <summary>Gives the payloads that arrive during a short time: for what must <b>not</b> be received.</summary>
    public async Task<List<string>> DrainAsync(CancellationToken ct)
    {
        await Task.Delay(500, ct);

        var payloads = new List<string>();
        while (_payloads.Reader.TryRead(out var payload))
            payloads.Add(payload);

        return payloads;
    }
}

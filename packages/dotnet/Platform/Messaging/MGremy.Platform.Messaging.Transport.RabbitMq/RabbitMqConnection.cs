using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace MGremy.Platform.Messaging.Transport.RabbitMq;

/// <summary>
///     The one connection of the process to RabbitMQ, opened when first needed. The client reopens it, with its
///     queues and consumers, when it is lost.
/// </summary>
internal sealed class RabbitMqConnection : IAsyncDisposable
{
    private readonly ConnectionFactory _factory;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;

    public RabbitMqConnection(IOptions<RabbitMqOption> option)
    {
        _factory = new ConnectionFactory { Uri = new Uri(option.Value.ConnectionString) };
    }

    public async Task<IConnection> GetAsync(CancellationToken ct)
    {
        if (_connection is not null) return _connection;

        await _lock.WaitAsync(ct);
        try
        {
            return _connection ??= await _factory.CreateConnectionAsync(ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();

        _lock.Dispose();
    }
}

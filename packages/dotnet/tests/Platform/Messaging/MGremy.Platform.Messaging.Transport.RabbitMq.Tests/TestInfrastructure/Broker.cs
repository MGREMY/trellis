using System.Text;
using MGremy.Tests.Shared.Containers;
using RabbitMQ.Client;

namespace MGremy.Platform.Messaging.Transport.RabbitMq.Tests.TestInfrastructure;

/// <summary>
/// A virtual host of its own on the shared RabbitMQ: the exchanges and queues of a test never meet the ones of another.
/// Reads and writes it as another application would.
/// </summary>
public sealed class Broker : IAsyncDisposable
{
    private readonly RabbitMqFixture _rabbitMq;
    private readonly string _virtualHost;
    private readonly IConnection _connection;
    private readonly IChannel _channel;

    public string ConnectionString { get; }

    private Broker(RabbitMqFixture rabbitMq, string virtualHost, string connectionString, IConnection connection, IChannel channel)
    {
        _rabbitMq = rabbitMq;
        _virtualHost = virtualHost;
        ConnectionString = connectionString;
        _connection = connection;
        _channel = channel;
    }

    public static async Task<Broker> CreateAsync(RabbitMqFixture rabbitMq, CancellationToken ct)
    {
        var virtualHost = $"test-{Guid.NewGuid():N}";
        var connectionString = await rabbitMq.CreateVirtualHostAsync(virtualHost, ct);
        var connection = await new ConnectionFactory { Uri = new Uri(connectionString) }.CreateConnectionAsync(ct);
        var channel = await connection.CreateChannelAsync(cancellationToken: ct);

        return new Broker(rabbitMq, virtualHost, connectionString, connection, channel);
    }

    /// <summary>The number of messages waiting in a queue.</summary>
    public async Task<uint> CountAsync(string queue, CancellationToken ct)
    {
        var declared = await _channel.QueueDeclarePassiveAsync(queue, ct);

        return declared.MessageCount;
    }

    /// <summary>Takes the next message of a queue, if any.</summary>
    public Task<BasicGetResult?> GetAsync(string queue, CancellationToken ct)
    {
        return _channel.BasicGetAsync(queue, autoAck: true, ct);
    }

    /// <summary>Publishes a message as an application not using the package would, with the properties it is given.</summary>
    public async Task PublishAsync(string exchange, string routingKey, string? messageId, string body, CancellationToken ct)
    {
        await _channel.BasicPublishAsync(
            exchange,
            routingKey,
            mandatory: false,
            new BasicProperties { MessageId = messageId },
            Encoding.UTF8.GetBytes(body),
            ct);
    }

    /// <summary>Whether an exchange exists: declaring a missing one passively closes the channel, so a channel of its own.</summary>
    public async Task<bool> ExchangeExistsAsync(string exchange, CancellationToken ct)
    {
        await using var channel = await _connection.CreateChannelAsync(cancellationToken: ct);

        try
        {
            await channel.ExchangeDeclarePassiveAsync(exchange, ct);

            return true;
        }
        catch (RabbitMQ.Client.Exceptions.OperationInterruptedException)
        {
            return false;
        }
    }

    public Task DeleteExchangeAsync(string exchange, CancellationToken ct)
    {
        return _channel.ExchangeDeleteAsync(exchange, cancellationToken: ct);
    }

    public async ValueTask DisposeAsync()
    {
        await _channel.DisposeAsync();
        await _connection.DisposeAsync();
        await _rabbitMq.DeleteVirtualHostAsync(_virtualHost, CancellationToken.None);
    }
}

public static class Eventually
{
    /// <summary>Waits for something that travels through the broker to be true.</summary>
    public static async Task ShouldBeTrueAsync(Func<Task<bool>> condition, CancellationToken ct)
    {
        for (var i = 0; i < 300 && !await condition(); i++)
            await Task.Delay(50, ct);

        (await condition()).ShouldBeTrue();
    }

    public static Task ShouldBeTrueAsync(Func<bool> condition, CancellationToken ct)
    {
        return ShouldBeTrueAsync(() => Task.FromResult(condition()), ct);
    }
}

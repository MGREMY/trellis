using MGremy.Platform.Messaging;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace MGremy.Platform.Messaging.Brighter.Worker;

/// <summary>
///     Settles the queues that no active module uses any more, before the consumers start: an empty one is deleted, the
///     others receive nothing new, keep their messages and make the Worker <c>Degraded</c>.
/// </summary>
internal sealed class QueueReconciler : IHostedService, IHealthCheck
{
    private readonly WorkerConnections _connections;
    private readonly MessageHandlerRegistration[] _handlers;
    private readonly ILogger<QueueReconciler> _logger;
    private readonly List<string> _leftovers = [];

    public QueueReconciler(WorkerConnections connections, IEnumerable<MessageHandlerRegistration> handlers, ILogger<QueueReconciler> logger)
    {
        _connections = connections;
        _handlers = handlers.ToArray();
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var database = NpgsqlDataSource.Create(_connections.Database);

        // Before the consumers create them: a queue missing from the table would never be found again
        await using (var command = database.CreateCommand(
                         """
                         INSERT INTO messaging.known_queues (queue, exchange, routing_key)
                         SELECT * FROM unnest($1, $2, $3) ON CONFLICT DO NOTHING
                         """))
        {
            command.Parameters.Add(new NpgsqlParameter<string[]> { TypedValue = [.. _handlers.Select(x => x.QueueName)] });
            command.Parameters.Add(new NpgsqlParameter<string[]> { TypedValue = [.. _handlers.Select(x => x.PublisherId)] });
            command.Parameters.Add(new NpgsqlParameter<string[]> { TypedValue = [.. _handlers.Select(x => x.MessageName)] });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        var unused = await ReadUnusedAsync(database, cancellationToken);
        if (unused.Count == 0) return;

        await using var broker = await new ConnectionFactory { Uri = new Uri(_connections.RabbitMq) }.CreateConnectionAsync(cancellationToken);
        foreach (var queue in unused)
        {
            if (await SettleAsync(broker, queue, cancellationToken) is { } problem)
            {
                _logger.LogWarning("{Problem}", problem);
                _leftovers.Add(problem);
                continue;
            }

            await using var command = database.CreateCommand("DELETE FROM messaging.known_queues WHERE queue = $1");
            command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = queue.Name });
            await command.ExecuteNonQueryAsync(cancellationToken);
            _logger.LogInformation("The queue {Queue} was empty and no active module uses it: it is deleted", queue.Name);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_leftovers.Count == 0
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Degraded(string.Join(' ', _leftovers)));
    }

    /// <summary>Returns what is left of the queue, or null when it is gone.</summary>
    private static async Task<string?> SettleAsync(IConnection broker, KnownQueue queue, CancellationToken ct)
    {
        var errorQueue = MessagingSetup.ErrorQueue(queue.Name);

        if (await TryDeleteAsync(broker, queue.Name, ct))
            return await TryDeleteAsync(broker, errorQueue, ct)
                ? null
                : $"The queue '{errorQueue}' still holds messages, and no active module uses it.";

        await using var channel = await broker.CreateChannelAsync(cancellationToken: ct);

        // Unbinding it would make the other Worker lose messages
        if (await channel.ConsumerCountAsync(queue.Name, ct) > 0)
            return $"The queue '{queue.Name}' is used by another Worker but by no active module of this one: " +
                   "the Workers must have the same modules. Restart this one once the other is stopped.";

        await channel.QueueUnbindAsync(queue.Name, queue.Exchange, queue.RoutingKey, cancellationToken: ct);

        return $"The queue '{queue.Name}' still holds messages, and no active module uses it: it receives nothing new, " +
               "and its messages will be handled if its module is enabled again.";
    }

    // The broker checks and deletes in one step. A queue that does not exist counts as deleted.
    private static async Task<bool> TryDeleteAsync(IConnection broker, string queue, CancellationToken ct)
    {
        // Its own channel: the broker closes it when it refuses
        await using var channel = await broker.CreateChannelAsync(cancellationToken: ct);
        try
        {
            await channel.QueueDeleteAsync(queue, ifUnused: true, ifEmpty: true, cancellationToken: ct);

            return true;
        }
        catch (OperationInterruptedException exception) when (exception.ShutdownReason?.ReplyCode == Constants.PreconditionFailed)
        {
            return false;
        }
    }

    private async Task<List<KnownQueue>> ReadUnusedAsync(NpgsqlDataSource database, CancellationToken ct)
    {
        await using var command = database.CreateCommand(
            "SELECT queue, exchange, routing_key FROM messaging.known_queues WHERE queue <> ALL ($1) ORDER BY queue");
        command.Parameters.Add(new NpgsqlParameter<string[]> { TypedValue = [.. _handlers.Select(x => x.QueueName)] });
        await using var reader = await command.ExecuteReaderAsync(ct);

        var queues = new List<KnownQueue>();
        while (await reader.ReadAsync(ct))
            queues.Add(new KnownQueue(reader.GetString(0), reader.GetString(1), reader.GetString(2)));

        return queues;
    }

    private sealed record KnownQueue(string Name, string Exchange, string RoutingKey);
}

internal sealed record WorkerConnections(string Database, string RabbitMq);

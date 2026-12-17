using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Abstractions.Transport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Messaging.Sending;

/// <summary>
///     Sends the messages of the outbox to the broker, batch after batch, in every Worker at the same time: the claims
///     of the outbox keep two Workers from sending the same message.
/// </summary>
internal sealed class OutboxSender : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IMessageTransport _transport;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OutboxSender> _logger;
    private readonly MessagingOption _option;

    public OutboxSender(
        IServiceScopeFactory scopes,
        IMessageTransport transport,
        TimeProvider timeProvider,
        ILogger<OutboxSender> logger,
        IOptions<MessagingOption> option)
    {
        _scopes = scopes;
        _transport = transport;
        _timeProvider = timeProvider;
        _logger = logger;
        _option = option.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            bool full;

            try
            {
                full = await SendBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                // The database or the broker is down: the host keeps running, and tries again later
                _logger.LogError(e, "The messages of the outbox could not be sent: trying again later");
                full = false;
            }

            // A full batch means more are waiting: the next one is sent at once
            if (!full)
                await WaitAsync(stoppingToken);
        }
    }

    /// <returns><c>true</c> when the batch was full.</returns>
    private async Task<bool> SendBatchAsync(CancellationToken ct)
    {
        // A scope per batch: the DbContext of the outbox does not grow with the life of the host
        await using var scope = _scopes.CreateAsyncScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutboxStore>();

        var claimedUntil = _timeProvider.GetUtcNow() + _option.ClaimDuration;
        var messages = await outbox.ClaimAsync(_option.BatchSize, claimedUntil, ct);
        if (messages is []) return false;

        var sent = new List<Guid>(messages.Count);
        try
        {
            foreach (var message in messages)
            {
                await _transport.SendAsync(message, ct);
                sent.Add(message.Id);
            }
        }
        finally
        {
            // Even after a failure: the messages already sent must not be sent again. The others stay claimed, and are
            // sent again once their claim expires
            if (sent is not [])
                await outbox.CompleteAsync(sent, CancellationToken.None);
        }

        return messages.Count == _option.BatchSize;
    }

    private async Task WaitAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(_option.SendInterval, _timeProvider, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Stopping: the loop ends
        }
    }
}

using System.Collections.Frozen;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Actors;
using MGremy.Platform.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Paramore.Brighter;
using Paramore.Brighter.Actions;

namespace MGremy.Platform.Messaging.Brighter.Worker;

/// <summary>
///     Runs the handler of a message once: the inbox row, the work of the handler and the messages it publishes are in one
///     transaction. A message that keeps failing, or that cannot be read, goes to the error queue.
/// </summary>
/// <remarks>
///     The inbox of Brighter 10.8.2 is written after the handler, in another transaction. The retries are done here, with
///     the message still in its queue: Brighter publishes it again, then acknowledges it even when that failed.
/// </remarks>
internal sealed class MessageProcessor<TDbContext>
    where TDbContext : DbContext
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<MessageProcessor<TDbContext>> _logger;
    private readonly FrozenDictionary<string, MessageHandlerRegistration> _handlers;

    public MessageProcessor(
        IServiceScopeFactory scopes,
        IHostApplicationLifetime lifetime,
        ILogger<MessageProcessor<TDbContext>> logger,
        IEnumerable<MessageHandlerRegistration> handlers)
    {
        _scopes = scopes;
        _lifetime = lifetime;
        _logger = logger;
        _handlers = handlers.ToFrozenDictionary(x => x.QueueName);
    }

    public async Task ProcessAsync(string queue, Message message)
    {
        using var activity = ContinueTrace(message);
        var handler = _handlers[queue];
        var payload = Read(message, handler);
        var actor = ReadActor(message, queue);

        for (var attempt = 1; ; attempt++)
            try
            {
                await HandleOnceAsync(handler, message.Id.Value, payload, actor);

                return;
            }
            catch (Exception exception) when (attempt > MessagingSetup.Retries)
            {
                _logger.LogError(exception, "The message {MessageId} of {Queue} failed {Attempts} times: it goes to {ErrorQueue}",
                    message.Id.Value, queue, attempt, MessagingSetup.ErrorQueue(queue));

                throw new RejectMessageAction(exception.Message, exception);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "The message {MessageId} of {Queue} failed, attempt {Attempt}: it will be tried again",
                    message.Id.Value, queue, attempt);

                await WaitAsync();
            }
    }

    // Brighter creates no span when the trace is not sampled: the trace id would be the one of its message pump
    private static Activity? ContinueTrace(Message message)
    {
        return ActivityContext.TryParse(message.Header.TraceParent?.Value, null, out var origin) && Activity.Current?.TraceId != origin.TraceId
            ? new Activity("handle message").SetParentId(origin.TraceId, origin.SpanId, origin.TraceFlags).Start()
            : null;
    }

    private static object Read(Message message, MessageHandlerRegistration handler)
    {
        try
        {
            return JsonSerializer.Deserialize(message.Body.Memory.Span, handler.MessageType, JsonSerializerOptions.Web)
                   ?? throw new JsonException("The body is null.");
        }
        catch (Exception exception)
        {
            // Trying again would read the same body
            throw new InvalidMessageAction($"The body is not a {handler.MessageType.Name}: {exception.Message}", exception);
        }
    }

    private Actor ReadActor(Message message, string queue)
    {
        var header = message.Header.Bag.GetValueOrDefault(MessagingSetup.InitiatedByHeader)?.ToString();

        if (!InitiatedBy.TryParse(header, out var actor))
            _logger.LogWarning("The message {MessageId} of {Queue} has the header {Header} = '{Value}', which names no actor: it is handled as anonymous",
                message.Id.Value, queue, MessagingSetup.InitiatedByHeader, header);

        return actor;
    }

    private async Task WaitAsync()
    {
        try
        {
            await Task.Delay(MessagingSetup.RetryDelay, _lifetime.ApplicationStopping);
        }
        catch (OperationCanceledException exception)
        {
            throw new DontAckAction("The Worker is stopping: the message goes back to its queue.", exception);
        }
    }

    // No cancellation token: a Worker that stops finishes its current messages
    private async Task HandleOnceAsync(MessageHandlerRegistration registration, string messageId, object payload, Actor actor)
    {
        // One scope for each attempt: the DbContext of a failed one still tracks its changes
        await using var scope = _scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ActorContext>().Set(actor);

        var db = scope.ServiceProvider.GetRequiredService<TDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Claimed first: a duplicate received at the same time waits here until this transaction ends
        var claimed = await db.Database.ExecuteSqlAsync(
            $"INSERT INTO messaging.inbox (message_id, queue) VALUES ({messageId}, {registration.QueueName}) ON CONFLICT DO NOTHING");
        if (claimed == 0)
        {
            _logger.LogInformation("The message {MessageId} of {Queue} was already handled: it is ignored", messageId, registration.QueueName);

            return;
        }

        var handler = scope.ServiceProvider.GetRequiredService(registration.HandlerType);
        await (Task)typeof(IMessageHandler<>).MakeGenericType(registration.MessageType)
            .GetMethod(nameof(IMessageHandler<>.HandleAsync))!
            .Invoke(handler, BindingFlags.DoNotWrapExceptions, null, [payload, CancellationToken.None], null)!;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}

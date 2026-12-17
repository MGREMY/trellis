using System.Diagnostics;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Messaging.Abstractions.Consumers;
using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Actors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Messaging.Receiving;

/// <summary>
///     Handles a message received from a queue: once per queue thanks to the inbox, as the actor who started the chain,
///     in the trace of the code that published it, and tried again when it fails.
/// </summary>
internal sealed class MessageProcessor
{
    private static readonly ActivitySource ActivitySource = new(MessagingTelemetryConstants.ActivitySourceName);

    private readonly IServiceScopeFactory _scopes;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MessageProcessor> _logger;
    private readonly MessagingOption _option;

    public MessageProcessor(
        IServiceScopeFactory scopes,
        TimeProvider timeProvider,
        ILogger<MessageProcessor> logger,
        IOptions<MessagingOption> option)
    {
        _scopes = scopes;
        _timeProvider = timeProvider;
        _logger = logger;
        _option = option.Value;
    }

    /// <summary>Handles a message, and throws when every try failed: the transport moves it to the error queue.</summary>
    public async Task ProcessAsync(MessageHandlerRegistration registration, IncomingMessage message, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await HandleOnceAsync(registration, message, ct);
                return;
            }
            catch (Exception e) when (attempt < _option.Retries && !ct.IsCancellationRequested)
            {
                // Every failure is tried again, even a body that cannot be read: telling them apart is not worth it
                _logger.LogWarning(
                    e,
                    "The message {MessageId} of {Queue} failed, try {Attempt} of {Tries}: trying again",
                    message.Id,
                    registration.QueueName,
                    attempt + 1,
                    _option.Retries + 1);

                await Task.Delay(_option.RetryDelay, _timeProvider, ct);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                _logger.LogError(
                    e,
                    "The message {MessageId} of {Queue} failed {Tries} times: it goes to the error queue",
                    message.Id,
                    registration.QueueName,
                    _option.Retries + 1);

                throw;
            }
        }
    }

    private async Task HandleOnceAsync(
        MessageHandlerRegistration registration,
        IncomingMessage message,
        CancellationToken ct)
    {
        // The trace of the publisher goes on here: the handling shows under the request that published the message
        ActivityContext.TryParse(message.TraceParent, null, out var parent);
        using var activity = ActivitySource.StartActivity($"{registration.QueueName} process", ActivityKind.Consumer, parent);
        activity?.SetTag("messaging.message.id", message.Id);

        // A scope per try: a failed try leaves nothing to the next one
        await using var scope = _scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;

        services.GetRequiredService<ActorContext>().Set(ReadActor(message));

        var inbox = services.GetRequiredService<IInboxStore>();
        await inbox.ExecuteAsync(
            async token =>
            {
                if (!await inbox.TryAddAsync(message.Id, registration.QueueName, token))
                {
                    _logger.LogInformation(
                        "The message {MessageId} of {Queue} was already handled: it is ignored",
                        message.Id,
                        registration.QueueName);
                    return;
                }

                await registration.HandleAsync(services, message.Body, token);
            },
            ct);
    }

    private Actor ReadActor(IncomingMessage message)
    {
        if (InitiatedBy.TryParse(message.InitiatedBy, out var actor))
            return actor;

        // Still handled: losing the message for its actor would be worse than an anonymous handling
        _logger.LogWarning(
            "The message {MessageId} has no valid actor ('{InitiatedBy}'): it is handled as anonymous",
            message.Id,
            message.InitiatedBy);

        return actor;
    }
}

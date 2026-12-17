using System.Diagnostics;
using System.Text.Json;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Actors;

namespace MGremy.Platform.Messaging.Publishing;

/// <summary>
///     Turns a message into a row of the outbox: a Worker sends it later. Nothing here talks to the broker.
/// </summary>
internal sealed class MessageBus : IMessageBus
{
    private readonly IOutboxStore _outbox;
    private readonly ICurrentActor _actor;
    private readonly IModuleState _modules;
    private readonly TimeProvider _timeProvider;

    public MessageBus(IOutboxStore outbox, ICurrentActor actor, IModuleState modules, TimeProvider timeProvider)
    {
        _outbox = outbox;
        _actor = actor;
        _modules = modules;
        _timeProvider = timeProvider;
    }

    public async Task PublishOnSaveAsync<T>(string moduleId, T message, CancellationToken ct = default)
        where T : class
    {
        _outbox.Add(await CreateAsync(moduleId, message, ct));
    }

    public async Task SendOnSaveAsync<T>(string moduleId, T command, CancellationToken ct = default)
        where T : class
    {
        ThrowIfInactive(moduleId, command);

        _outbox.Add(await CreateAsync(moduleId, command, ct));
    }

    public async Task PublishAsync<T>(string moduleId, T message, CancellationToken ct = default)
        where T : class
    {
        await _outbox.AddNowAsync(await CreateAsync(moduleId, message, ct), ct);
    }

    public async Task SendAsync<T>(string moduleId, T command, CancellationToken ct = default)
        where T : class
    {
        ThrowIfInactive(moduleId, command);

        await _outbox.AddNowAsync(await CreateAsync(moduleId, command, ct), ct);
    }

    private async Task<OutgoingMessage> CreateAsync(string moduleId, object message, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleId);
        ArgumentNullException.ThrowIfNull(message);

        var now = _timeProvider.GetUtcNow();

        return new OutgoingMessage(
            // Ordered by time: the rows of the outbox are written next to each other
            Guid.CreateVersion7(now),
            moduleId,
            MessageNames.Message(moduleId, message.GetType()),
            // The runtime type: a message given as a base type keeps all its fields
            JsonSerializer.Serialize(message, message.GetType(), JsonSerializerOptions.Web),
            InitiatedBy.Format(await _actor.GetAsync(ct)),
            // The handlers continue the trace of the code that published the message
            Activity.Current is { IdFormat: ActivityIdFormat.W3C, Id: { } traceParent } ? traceParent : null,
            now);
    }

    private void ThrowIfInactive(string moduleId, object command)
    {
        // No Worker of this application would ever handle the command: better fail now than lose it
        if (!_modules.IsActive(moduleId))
            throw new InvalidOperationException(
                $"The command '{command.GetType().Name}' cannot be sent: the module '{moduleId}', which handles it, is not active.");
    }
}

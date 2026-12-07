using System.Diagnostics;
using System.Net.Mime;
using System.Text.Json;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules;
using Microsoft.EntityFrameworkCore;
using Paramore.Brighter;
using Paramore.Brighter.Observability;

namespace MGremy.Platform.Messaging.Brighter;

/// <summary>Keeps the messages of the scope until its DbContext saves (<see cref="DepositInterceptor{TDbContext}" />).</summary>
internal sealed class MessageBus<TDbContext> : IMessageBus, IDisposable
    where TDbContext : DbContext
{
    private readonly TDbContext _db;
    private readonly DepositInterceptor<TDbContext> _interceptor;
    private readonly PendingMessages _pending;
    private readonly ICurrentActor _actor;
    private readonly IModuleState _modules;
    private readonly ModuleCatalog _catalog;

    public MessageBus(
        TDbContext db,
        DepositInterceptor<TDbContext> interceptor,
        ICurrentActor actor,
        IModuleState modules,
        ModuleCatalog catalog)
    {
        _db = db;
        _interceptor = interceptor;
        _pending = interceptor.Attach(db);
        _actor = actor;
        _modules = modules;
        _catalog = catalog;
    }

    public async Task PublishAsync<T>(T message, CancellationToken ct = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(message);

        await AddAsync(message, _catalog.GetModuleId(message.GetType()), MessageType.MT_EVENT, ct);
    }

    public async Task SendAsync<T>(T command, CancellationToken ct = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(command);

        var recipientId = _catalog.GetModuleId(command.GetType());
        if (!_modules.IsActive(recipientId))
            throw new InvalidOperationException(
                $"The command '{command.GetType().Name}' cannot be sent: the module '{recipientId}', which handles it, is not active.");

        await AddAsync(command, recipientId, MessageType.MT_COMMAND, ct);
    }

    public void Dispose()
    {
        _interceptor.Detach(_db);
    }

    private async Task AddAsync(object message, string moduleId, MessageType messageType, CancellationToken ct)
    {
        var header = new MessageHeader(
            Id.Create(Guid.CreateVersion7().ToString()),
            new RoutingKey(ModuleNames.Message(moduleId, message.GetType())),
            messageType,
            contentType: new ContentType(MediaTypeNames.Application.Json),
            traceParent: Activity.Current is { IdFormat: ActivityIdFormat.W3C, Id: { } id } ? new TraceParent(id) : null);
        header.Bag[MessagingSetup.InitiatedByHeader] = InitiatedBy.Format(await _actor.GetAsync(ct));

        _pending.Messages.Add(new Message(
            header,
            new MessageBody(JsonSerializer.Serialize(message, message.GetType(), JsonSerializerOptions.Web))));
    }
}

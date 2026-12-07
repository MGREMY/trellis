using Microsoft.EntityFrameworkCore;
using Paramore.Brighter;

namespace MGremy.Platform.Messaging.Brighter.Worker;

/// <summary>
///     The only request Brighter knows: a message as received. Brighter finds handlers by request type, while two modules
///     can handle the same message: the queue says which one it is for.
/// </summary>
internal sealed class InboundMessage : Command
{
    public Message Message { get; }

    public InboundMessage(Message message)
        : base(message.Id)
    {
        Message = message;
    }
}

internal sealed class InboundMessageMapper : IAmAMessageMapperAsync<InboundMessage>
{
    public IRequestContext? Context { get; set; }

    public Task<Message> MapToMessageAsync(InboundMessage request, Publication publication, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("The messages are written by the bus.");
    }

    public Task<InboundMessage> MapToRequestAsync(Message message, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new InboundMessage(message));
    }
}

internal sealed class InboundMessageHandler<TDbContext> : RequestHandlerAsync<InboundMessage>
    where TDbContext : DbContext
{
    private readonly MessageProcessor<TDbContext> _processor;

    public InboundMessageHandler(MessageProcessor<TDbContext> processor)
    {
        _processor = processor;
    }

    public override async Task<InboundMessage> HandleAsync(InboundMessage command, CancellationToken cancellationToken = default)
    {
        // Set by the message pump of Brighter
        await _processor.ProcessAsync(Context!.Bag["ChannelName"].ToString()!, command.Message);

        return command;
    }
}

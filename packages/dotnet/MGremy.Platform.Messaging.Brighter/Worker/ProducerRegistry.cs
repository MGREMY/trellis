using System.Collections.Concurrent;
using Paramore.Brighter;

namespace MGremy.Platform.Messaging.Brighter.Worker;

/// <summary>
///     Finds the producer of a message from its name, <c>{module}.{message}</c>: one for each module, created on first use.
/// </summary>
/// <remarks>
///     The registry of Brighter wants every message listed, and one that is not stops the whole sweep. The name is enough
///     to know the exchange, so a module that this Worker does not declare is served like the others.
/// </remarks>
internal sealed class ProducerRegistry : IAmAProducerRegistry
{
    private readonly Func<string, IAmAMessageProducerAsync> _create;
    private readonly ConcurrentDictionary<string, IAmAMessageProducerAsync> _producers = new();

    public IEnumerable<IAmAMessageProducer> Producers => _producers.Values;

    public ProducerRegistry(Func<string, IAmAMessageProducerAsync> create)
    {
        _create = create;
    }

    public IAmAMessageProducer LookupBy(RoutingKey topic, CloudEventsType? requestType = null, RequestContext? requestContext = null)
    {
        return LookupAsyncBy(topic, requestType);
    }

    public IAmAMessageProducerAsync LookupAsyncBy(RoutingKey topic, CloudEventsType? requestType = null)
    {
        return _producers.GetOrAdd(topic.Value.Split('.')[0], _create);
    }

    public IAmAMessageProducerSync LookupSyncBy(RoutingKey topic, CloudEventsType? requestType = null)
    {
        throw new NotSupportedException("The messages are only sent by the sweeper, which is asynchronous.");
    }

    public void CloseAll()
    {
        foreach (var exchange in _producers.Keys)
            if (_producers.TryRemove(exchange, out var producer))
                (producer as IDisposable)?.Dispose();
    }

    public void Dispose()
    {
        CloseAll();
    }
}

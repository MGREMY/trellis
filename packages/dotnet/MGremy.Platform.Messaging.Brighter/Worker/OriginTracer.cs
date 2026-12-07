using System.Diagnostics;
using Paramore.Brighter;
using Paramore.Brighter.Observability;

namespace MGremy.Platform.Messaging.Brighter.Worker;

/// <summary>
///     Sends a message in the trace of its publisher, stored in the outbox. Brighter attaches it to the span of the sweep
///     instead, and the trace of the request is lost.
/// </summary>
/// <remarks>The interface is named again to take the method over: the one of the base class is not virtual.</remarks>
internal sealed class OriginTracer : BrighterTracer, IAmABrighterTracer
{
    public new Activity? CreateProducerSpan(
        Publication publication,
        Message? message,
        Activity? parentActivity,
        InstrumentationOptions instrumentationOptions = InstrumentationOptions.All)
    {
        return message?.Header.TraceParent?.Value is { Length: > 0 } origin
            ? ActivitySource.StartActivity($"{message.Header.Topic} publish", ActivityKind.Producer, origin)
            : base.CreateProducerSpan(publication, message, parentActivity, instrumentationOptions);
    }
}

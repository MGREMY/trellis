namespace MGremy.Platform.Messaging.Transport.RabbitMq;

internal static class RabbitMqConstants
{
    /// <summary>The exchange of the error queues. The dot keeps it apart from the module exchanges: a module id has none.</summary>
    public const string ErrorExchange = "messaging.errors";

    /// <summary>The suffix of the error queue of a queue: <c>posts.on.blogs.blog-archived.errors</c>.</summary>
    public const string ErrorQueueSuffix = ".errors";

    /// <summary>The header carrying the actor who started the chain of messages.</summary>
    public const string InitiatedByHeader = "initiated-by";

    /// <summary>
    ///     The header carrying the W3C trace of the code that published the message. Not <c>traceparent</c>: the client
    ///     writes its own there when sending, the trace of the Worker sending the outbox, not of the code publishing.
    /// </summary>
    public const string TraceParentHeader = "origin-traceparent";

    /// <summary>The content type of the bodies.</summary>
    public const string ContentType = "application/json";
}

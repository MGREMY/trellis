namespace MGremy.Platform.Messaging;

/// <summary>
///     A message handled by an active module. Every one is registered as a singleton, for the messaging library of the
///     host to read; the handler is registered as a scoped service under <paramref name="HandlerType" />.
/// </summary>
/// <param name="ModuleId">The identifier of the module handling the message.</param>
/// <param name="PublisherId">The identifier of the module declaring the message.</param>
/// <param name="MessageType">The type of the message.</param>
/// <param name="HandlerType">The type of the handler.</param>
/// <param name="MessageName">The name of the message, such as <c>blogs.blog-archived</c>.</param>
/// <param name="QueueName">The queue of the module for this message, such as <c>posts.on.blogs.blog-archived</c>.</param>
/// <param name="Parallelism">How many messages of the queue a Worker handles at the same time, at least 1.</param>
public sealed record MessageHandlerRegistration(
    string ModuleId,
    string PublisherId,
    Type MessageType,
    Type HandlerType,
    string MessageName,
    string QueueName,
    int Parallelism);

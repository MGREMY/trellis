namespace MGremy.Platform.Messaging.Abstractions.Consumers;

/// <summary>
///     A message handled by an active module. Every one is registered as a singleton, for the messaging library of the
///     host to read.
/// </summary>
/// <param name="ModuleId">The identifier of the module handling the message.</param>
/// <param name="PublisherId">The module the message belongs to: the publisher of an event, the handler of a command.</param>
/// <param name="HandlerName">The name of the handler class, for the messages of the startup checks.</param>
/// <param name="MessageName">The name of the message, such as <c>blogs.blog-archived</c>.</param>
/// <param name="QueueName">The queue of the module for this message, such as <c>posts.on.blogs.blog-archived</c>.</param>
/// <param name="Parallelism">How many messages of the queue a Worker handles at the same time, at least 1.</param>
/// <param name="HandleAsync">
///     Reads the body of a message, written in JSON with <see cref="System.Text.Json.JsonSerializerOptions.Web" />, and
///     passes it to the handler resolved from the given services. It is built where the types of the message and of the
///     handler are known, so the messaging library calls it without knowing those types.
/// </param>
public sealed record MessageHandlerRegistration(
    string ModuleId,
    string PublisherId,
    string HandlerName,
    string MessageName,
    string QueueName,
    int Parallelism,
    Func<IServiceProvider, string, CancellationToken, Task> HandleAsync);

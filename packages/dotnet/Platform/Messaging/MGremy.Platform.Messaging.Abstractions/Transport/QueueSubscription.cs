namespace MGremy.Platform.Messaging.Abstractions.Transport;

/// <summary>
///     A queue of a module, receiving one message: an event of another module, or a command of the module itself.
/// </summary>
/// <param name="Queue">The name of the queue, such as <c>posts.on.blogs.blog-archived</c>.</param>
/// <param name="ModuleId">The module the name of the message belongs to, such as <c>blogs</c>.</param>
/// <param name="MessageName">The name of the message, such as <c>blogs.blog-archived</c>.</param>
/// <param name="Parallelism">How many messages of the queue are handled at the same time, at least 1.</param>
public sealed record QueueSubscription(string Queue, string ModuleId, string MessageName, int Parallelism);

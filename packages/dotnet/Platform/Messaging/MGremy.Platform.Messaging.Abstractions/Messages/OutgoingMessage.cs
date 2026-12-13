namespace MGremy.Platform.Messaging.Abstractions.Messages;

/// <summary>
///     A message waiting in the outbox to be sent to the broker.
/// </summary>
/// <param name="Id">The identifier of the message, which the receiving modules use to handle it once.</param>
/// <param name="ModuleId">
///     The module the name of the message belongs to: the publisher of an event, the handler of a command.
/// </param>
/// <param name="Name">The name of the message, such as <c>blogs.blog-archived</c>.</param>
/// <param name="Body">The message, in JSON.</param>
/// <param name="InitiatedBy">The actor who started the chain of messages, such as <c>user:{id}</c>.</param>
/// <param name="TraceParent">The W3C trace of the code that published the message, if it had one.</param>
/// <param name="CreatedAt">When the message was published.</param>
public sealed record OutgoingMessage(
    Guid Id,
    string ModuleId,
    string Name,
    string Body,
    string InitiatedBy,
    string? TraceParent,
    DateTimeOffset CreatedAt);

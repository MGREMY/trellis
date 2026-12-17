namespace MGremy.Platform.Messaging.Abstractions.Messages;

/// <summary>
///     A message received from a queue.
/// </summary>
/// <param name="Id">The identifier given by the publisher, the same in every queue receiving the message.</param>
/// <param name="Name">The name of the message, such as <c>blogs.blog-archived</c>.</param>
/// <param name="Body">The message, in JSON.</param>
/// <param name="InitiatedBy">The actor who started the chain of messages, if the message carries one.</param>
/// <param name="TraceParent">The W3C trace of the code that published the message, if it had one.</param>
public sealed record IncomingMessage(
    Guid Id,
    string Name,
    string Body,
    string? InitiatedBy,
    string? TraceParent);

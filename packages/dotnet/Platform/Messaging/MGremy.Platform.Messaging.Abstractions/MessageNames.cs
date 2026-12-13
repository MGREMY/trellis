using System.Text.Json;

namespace MGremy.Platform.Messaging.Abstractions;

/// <summary>
///     The names of the messages on the wire. Publishers and handlers compute the same name from the same module and
///     type: changing this rule cuts the existing queues off from their messages.
/// </summary>
public static class MessageNames
{
    /// <summary>
    ///     Gets the name of a message, or of the job of a scheduled command: <c>BlogArchived</c> of <c>blogs</c> gives
    ///     <c>blogs.blog-archived</c>.
    /// </summary>
    /// <param name="moduleId">The module the message belongs to: the publisher of an event, the handler of a command.</param>
    /// <param name="messageType">The type of the message.</param>
    /// <returns>The name of the message.</returns>
    public static string Message(string moduleId, Type messageType)
    {
        return $"{moduleId}.{JsonNamingPolicy.KebabCaseLower.ConvertName(messageType.Name)}";
    }
}

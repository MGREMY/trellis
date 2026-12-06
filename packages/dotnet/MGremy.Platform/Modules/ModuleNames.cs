using System.Text.Json;

namespace MGremy.Platform.Modules;

/// <summary>
///     Every name derived from the identifier of a module.
/// </summary>
public static class ModuleNames
{
    /// <summary>Gets the configuration section of a module: <c>blog-posts</c> gives <c>Modules:BlogPosts</c>.</summary>
    /// <param name="moduleId">The identifier of the module.</param>
    /// <returns>The path of the section.</returns>
    public static string ConfigurationSection(string moduleId)
    {
        var words = moduleId.Split('-', StringSplitOptions.RemoveEmptyEntries);

        return $"Modules:{string.Concat(words.Select(x => char.ToUpperInvariant(x[0]) + x[1..]))}";
    }

    /// <summary>Gets the name of a message: <c>BlogArchived</c> of <c>blogs</c> gives <c>blogs.blog-archived</c>.</summary>
    /// <param name="moduleId">The identifier of the module declaring the message.</param>
    /// <param name="messageType">The type of the message.</param>
    /// <returns>The name of the message.</returns>
    public static string Message(string moduleId, Type messageType)
    {
        return $"{moduleId}.{ToKebabCase(messageType.Name)}";
    }

    /// <summary>
    ///     Gets the queue of a module receiving a message: <c>BlogArchived</c> of <c>blogs</c> received by <c>posts</c>
    ///     gives <c>posts.on.blogs.blog-archived</c>.
    /// </summary>
    /// <param name="subscriberId">The identifier of the module handling the message.</param>
    /// <param name="publisherId">The identifier of the module declaring the message.</param>
    /// <param name="messageType">The type of the message.</param>
    /// <returns>The name of the queue.</returns>
    public static string Queue(string subscriberId, string publisherId, Type messageType)
    {
        return $"{subscriberId}.on.{Message(publisherId, messageType)}";
    }

    /// <summary>Gets the name of a scheduled job: <c>PurgeDrafts</c> of <c>blogs</c> gives <c>blogs.purge-drafts</c>.</summary>
    /// <param name="moduleId">The identifier of the module scheduling the command.</param>
    /// <param name="commandType">The type of the command.</param>
    /// <returns>The name of the job.</returns>
    public static string Job(string moduleId, Type commandType)
    {
        return $"{moduleId}.{ToKebabCase(commandType.Name)}";
    }

    /// <summary>Gets the SQL schema of a module: <c>blog-posts</c> gives <c>blog_posts</c>.</summary>
    /// <param name="moduleId">The identifier of the module.</param>
    /// <returns>The name of the schema.</returns>
    public static string Schema(string moduleId)
    {
        return moduleId.Replace('-', '_');
    }

    internal static string ToKebabCase(string name)
    {
        return JsonNamingPolicy.KebabCaseLower.ConvertName(name);
    }
}

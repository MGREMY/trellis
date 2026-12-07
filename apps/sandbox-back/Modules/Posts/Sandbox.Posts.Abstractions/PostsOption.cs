namespace Sandbox.Posts.Abstractions;

/// <summary>The configuration of the module, <c>Modules:Posts</c>.</summary>
public sealed class PostsOption
{
    /// <summary>How long a draft is kept.</summary>
    public TimeSpan DraftRetention { get; set; } = TimeSpan.FromDays(30);
}

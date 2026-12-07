namespace Sandbox.Posts.Abstractions;

/// <param name="PublishedAt">Null for a draft.</param>
public sealed record PostServiceResponse(Guid Id, Guid BlogId, string Title, DateTimeOffset? PublishedAt);

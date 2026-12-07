namespace Sandbox.Blogs.Contracts;

/// <summary>Event: a blog was created.</summary>
public sealed record BlogCreated(Guid BlogId, string Name);

namespace Sandbox.Blogs.Abstractions;

/// <param name="PostCount">Null when the module <c>posts</c> is not active.</param>
public sealed record BlogServiceResponse(
    Guid Id, string Name, string? Description, DateTimeOffset CreatedAt, Guid? CreatedBy, int? PostCount);

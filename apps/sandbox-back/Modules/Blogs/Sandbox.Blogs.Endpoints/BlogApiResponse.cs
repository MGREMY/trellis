using Sandbox.Blogs.Abstractions;
using System.Text.Json.Serialization;

namespace Sandbox.Blogs.Endpoints;

/// <param name="PostCount">Absent when the posts module is not active.</param>
public sealed record BlogApiResponse(
    Guid Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? PostCount)
{
    internal static BlogApiResponse From(BlogServiceResponse blog)
    {
        return new BlogApiResponse(blog.Id, blog.Name, blog.Description, blog.CreatedAt, blog.PostCount);
    }
}

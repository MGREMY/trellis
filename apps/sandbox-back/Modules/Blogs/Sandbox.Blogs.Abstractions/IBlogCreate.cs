using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Blogs.Abstractions;

public interface IBlogCreate : IServiceAsync<IBlogCreate.Request, BlogServiceResponse>
{
    public sealed record Request(string Name, string? Description);
}

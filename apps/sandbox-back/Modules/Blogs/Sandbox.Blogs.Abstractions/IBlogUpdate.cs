using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Blogs.Abstractions;

public interface IBlogUpdate : IServiceAsync<IBlogUpdate.Request, BlogServiceResponse>
{
    public sealed record Request(Guid Id, string Name, string? Description);
}

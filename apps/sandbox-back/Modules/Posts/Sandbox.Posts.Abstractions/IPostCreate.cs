using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Posts.Abstractions;

/// <summary>Creates a draft.</summary>
public interface IPostCreate : IServiceAsync<IPostCreate.Request, PostServiceResponse>
{
    public sealed record Request(Guid BlogId, string Title);
}

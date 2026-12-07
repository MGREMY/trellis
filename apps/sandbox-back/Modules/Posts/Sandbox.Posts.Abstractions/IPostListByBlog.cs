using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Posts.Abstractions;

public interface IPostListByBlog : IServiceAsync<Guid, PostServiceResponse[]>;

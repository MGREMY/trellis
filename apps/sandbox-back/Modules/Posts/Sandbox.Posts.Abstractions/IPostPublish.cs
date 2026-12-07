using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Posts.Abstractions;

public interface IPostPublish : IServiceAsync<Guid, PostServiceResponse>;

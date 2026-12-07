using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Blogs.Abstractions;

public interface IBlogGetById : IServiceAsync<Guid, BlogServiceResponse>;

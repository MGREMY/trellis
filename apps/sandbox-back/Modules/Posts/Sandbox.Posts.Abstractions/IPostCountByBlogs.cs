using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Posts.Abstractions;

/// <summary>The number of posts of each blog, in one query. A blog without post is absent.</summary>
public interface IPostCountByBlogs : IServiceAsync<IReadOnlyCollection<Guid>, IReadOnlyDictionary<Guid, int>>;

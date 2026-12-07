using MGremy.Platform.Abstractions.Messaging;
using Sandbox.Blogs.Contracts;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Consumers;

public static class PostsConsumersExtensions
{
    extension(IConsumersBuilder consumers)
    {
        public IConsumersBuilder AddPostsConsumers()
        {
            return consumers
                .Handle<BlogCreated, BlogCreatedHandler>()
                .Handle<PurgeDrafts, PurgeDraftsHandler>()
                .Schedule<PurgeDrafts>("0 4 * * *");
        }
    }
}

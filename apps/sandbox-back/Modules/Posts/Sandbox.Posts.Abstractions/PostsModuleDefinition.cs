using MGremy.Platform.Abstractions.Modules;
using Sandbox.Blogs.Contracts;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Abstractions;

public sealed class PostsModuleDefinition : IModuleDefinition
{
    public string Id => PostsModule.Id;

    public IReadOnlyList<string> Requires => [BlogsModule.Id];

    public IReadOnlyList<string> Optional => [];

    public IReadOnlyList<string> Permissions => PostsPermissions.All;
}

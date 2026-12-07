using MGremy.Platform.Abstractions.Modules;
using Sandbox.Blogs.Contracts;
using Sandbox.Posts.Contracts;

namespace Sandbox.Blogs.Abstractions;

public sealed class BlogsModuleDefinition : IModuleDefinition
{
    public string Id => BlogsModule.Id;

    public IReadOnlyList<string> Requires => [];

    public IReadOnlyList<string> Optional => [PostsModule.Id];

    public IReadOnlyList<string> Permissions => BlogsPermissions.All;
}

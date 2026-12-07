namespace Sandbox.Posts.Contracts;

public static class PostsPermissions
{
    public const string Read = $"{PostsModule.Id}:read";

    public const string Write = $"{PostsModule.Id}:write";

    public static readonly IReadOnlyList<string> All = [Read, Write];
}

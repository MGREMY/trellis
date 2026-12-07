namespace Sandbox.Blogs.Contracts;

public static class BlogsPermissions
{
    public const string Read = $"{BlogsModule.Id}:read";

    public const string Write = $"{BlogsModule.Id}:write";

    public static readonly IReadOnlyList<string> All = [Read, Write];
}

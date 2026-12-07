namespace Sandbox.Blogs.Contracts;

public static class BlogsErrors
{
    public const string NotFound = $"{BlogsModule.Id}.not_found";

    public const string NameTaken = $"{BlogsModule.Id}.name_taken";
}

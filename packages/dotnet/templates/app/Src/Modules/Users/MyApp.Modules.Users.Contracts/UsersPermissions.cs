namespace MyApp.Modules.Users.Contracts;

public static class UsersPermissions
{
    public const string Read = $"{UsersModule.Id}:read";
    public const string Write = $"{UsersModule.Id}:write";

    public static readonly IReadOnlyList<string> All = [Read, Write];
}

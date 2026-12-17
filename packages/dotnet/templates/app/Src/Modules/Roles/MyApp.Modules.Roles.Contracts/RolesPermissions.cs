namespace MyApp.Modules.Roles.Contracts;

public static class RolesPermissions
{
    public const string Read = $"{RolesModule.Id}:read";
    public const string Write = $"{RolesModule.Id}:write";

    public static readonly IReadOnlyList<string> All = [Read, Write];
}

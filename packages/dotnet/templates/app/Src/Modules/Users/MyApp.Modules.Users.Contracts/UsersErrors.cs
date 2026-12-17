namespace MyApp.Modules.Users.Contracts;

public static class UsersErrors
{
    public const string NotFound = $"{UsersModule.Id}.not_found";
    public const string Deleted = $"{UsersModule.Id}.deleted";
    public const string LastSuperadmin = $"{UsersModule.Id}.last_superadmin";
}

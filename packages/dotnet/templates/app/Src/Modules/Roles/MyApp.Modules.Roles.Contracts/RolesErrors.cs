namespace MyApp.Modules.Roles.Contracts;

public static class RolesErrors
{
    public const string NotFound = $"{RolesModule.Id}.not_found";
    public const string NameTaken = $"{RolesModule.Id}.name_taken";
    public const string SystemRole = $"{RolesModule.Id}.system_role";
    public const string InclusionCycle = $"{RolesModule.Id}.inclusion_cycle";
    public const string LastSuperadmin = $"{RolesModule.Id}.last_superadmin";
    public const string UnknownPermission = $"{RolesModule.Id}.unknown_permission";
}

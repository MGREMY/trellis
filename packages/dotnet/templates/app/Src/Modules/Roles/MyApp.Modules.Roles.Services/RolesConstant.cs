namespace MyApp.Modules.Roles.Services;

public static class RolesConstant
{
    public static class Cache
    {
        /// <summary>Holds the permissions of the user with this id.</summary>
        public static string UserPermissionsKey(Guid userId) => $"user-permissions:{userId}";

        /// <summary>Tags the permissions of the users having the role with this id, directly or through another one.</summary>
        public static string RoleTag(Guid roleId) => $"role:{roleId}";
    }
}

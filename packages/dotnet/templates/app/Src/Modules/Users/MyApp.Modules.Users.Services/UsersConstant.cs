namespace MyApp.Modules.Users.Services;

public static class UsersConstant
{
    public static class Cache
    {
        /// <summary>Holds the user with this id, or <c>null</c> when there is none.</summary>
        public static string UserKey(Guid id) => $"user:{id}";

        /// <summary>Holds the id of the user with this identity, or <c>null</c> when there is none.</summary>
        public static string UserIdKey(string authId) => $"user-id:{authId}";
    }
}

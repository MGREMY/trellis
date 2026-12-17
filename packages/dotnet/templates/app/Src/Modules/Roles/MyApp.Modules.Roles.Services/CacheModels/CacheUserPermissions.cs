namespace MyApp.Modules.Roles.Services.CacheModels;

internal sealed class CacheUserPermissions
{
    /// <summary>The permissions granted by the roles of the user, the ones of the inactive modules included.</summary>
    public required string[] Keys { get; init; }
}

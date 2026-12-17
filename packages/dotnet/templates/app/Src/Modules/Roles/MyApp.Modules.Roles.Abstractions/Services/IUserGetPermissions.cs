using MGremy.Platform.Abstractions.Services;

namespace MyApp.Modules.Roles.Abstractions.Services;

/// <summary>The permissions a user has through their roles, limited to the ones of the active modules.</summary>
public interface IUserGetPermissions : IServiceAsync<Guid, string[]>;

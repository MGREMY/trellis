using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Roles.Abstractions;

/// <summary>The permissions a user has through their roles, limited to those of the active modules.</summary>
public interface IUserPermissions : IServiceAsync<Guid, string[]>;

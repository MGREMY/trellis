using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Users.Abstractions;

/// <summary>Finds the user of an identity of the provider. Fails for an unknown or deleted user.</summary>
public interface IUserIdByAuthId : IServiceAsync<string, Guid>;

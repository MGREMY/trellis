using MGremy.Platform.Abstractions.Services;

namespace MyApp.Modules.Users.Abstractions.Services;

/// <summary>Finds the user of an identity of the provider. A deleted user is not found.</summary>
public interface IUserGetIdByAuthId : IServiceAsync<string, Guid>;

using MGremy.Platform.Abstractions.Services;

namespace MyApp.Modules.Users.Abstractions.Services;

/// <summary>
///     Creates the user at the first sign-in, and refuses a deleted one. An existing user is never overwritten.
/// </summary>
public interface IUserSync : IServiceAsync<IUserSync.Request>
{
    public sealed record Request(string AuthId, string UserName, string Email);
}

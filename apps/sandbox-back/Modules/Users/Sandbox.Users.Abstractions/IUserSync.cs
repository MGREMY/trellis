using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Users.Abstractions;

/// <summary>Creates the user at the first sign-in, and refuses a deleted one. The profile is never overwritten.</summary>
public interface IUserSync : IServiceAsync<IUserSync.Request>
{
    public sealed record Request(string AuthId, string UserName, string Email);
}

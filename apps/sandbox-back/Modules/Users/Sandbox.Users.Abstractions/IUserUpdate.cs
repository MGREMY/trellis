using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Users.Abstractions;

public interface IUserUpdate : IServiceAsync<IUserUpdate.Request, UserServiceResponse>
{
    /// <param name="Version">The version the caller read: a change made since then is a conflict.</param>
    public sealed record Request(Guid Id, string UserName, string Email, uint Version);
}

using Sandbox.Users.Abstractions;

namespace Sandbox.Users.Endpoints;

public sealed record UserApiResponse(Guid Id, string UserName, string Email, DateTimeOffset CreatedAt, uint Version)
{
    internal static UserApiResponse From(UserServiceResponse user)
    {
        return new UserApiResponse(user.Id, user.UserName, user.Email, user.CreatedAtUtc, user.Version);
    }
}

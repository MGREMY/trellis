using Sandbox.Domain.Users;
using Sandbox.Users.Abstractions;
using System.Linq.Expressions;

namespace Sandbox.Users.Services;

internal static class UserProjection
{
    public static readonly Expression<Func<User, UserServiceResponse>> ToResponse =
        x => new UserServiceResponse(x.Id, x.UserName, x.Email, x.CreatedAtUtc, x.Version);

    public static readonly Func<User, UserServiceResponse> ToResponseFunc = ToResponse.Compile();

    /// <summary>The cache key of the id of a user, found by their identity.</summary>
    public static string AuthIdKey(string authId)
    {
        return $"auth-id:{authId}";
    }
}

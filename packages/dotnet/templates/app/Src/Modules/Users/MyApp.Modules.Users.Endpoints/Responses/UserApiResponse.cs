using MyApp.Modules.Users.Abstractions.Responses;

namespace MyApp.Modules.Users.Endpoints.Responses;

public sealed record UserApiResponse(
    Guid Id,
    string UserName,
    string Email,
    DateTimeOffset CreatedAt,
    uint Version)
{
    public UserApiResponse(UserServiceResponse value)
        : this(value.Id, value.UserName, value.Email, value.CreatedAt, value.Version)
    {
    }
}

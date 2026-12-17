using MyApp.Modules.Users.Abstractions.Responses;

namespace MyApp.Modules.Users.Services.CacheModels;

internal sealed class CacheUser
{
    public required Guid Id { get; init; }
    public required string AuthId { get; init; }
    public required string UserName { get; init; }
    public required string Email { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset? UpdatedAt { get; init; }
    public required bool HasBeenModified { get; init; }
    public required bool IsDeleted { get; init; }
    public required DateTimeOffset? DeletedAt { get; init; }
    public required uint Version { get; init; }

    public static implicit operator UserServiceResponse(CacheUser user)
    {
        return new UserServiceResponse
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
            Version = user.Version
        };
    }
}

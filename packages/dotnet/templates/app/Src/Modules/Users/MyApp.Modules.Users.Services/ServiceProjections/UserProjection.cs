using System.Linq.Expressions;
using MyApp.Domain.Models.Models;
using MyApp.Modules.Users.Abstractions.Responses;
using MyApp.Modules.Users.Services.CacheModels;
using MyApp.Services.Abstractions.Responses;

namespace MyApp.Modules.Users.Services.ServiceProjections;

internal static class UserProjection
{
    internal static readonly Expression<Func<User, UserServiceResponse>> ToUserServiceResponse = user =>
        new UserServiceResponse
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
            Version = user.Version
        };

    internal static readonly Expression<Func<User, CacheUser>> ToCacheUser = user =>
        new CacheUser
        {
            Id = user.Id,
            AuthId = user.AuthId,
            UserName = user.UserName,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            HasBeenModified = user.HasBeenModified,
            IsDeleted = user.IsDeleted,
            DeletedAt = user.DeletedAt,
            Version = user.Version
        };

    internal static readonly Func<User, CacheUser> ToCacheUserFunc =
        ToCacheUser.Compile();

    internal static readonly Expression<Func<User, SearchItemServiceResponse>> ToSearchItemServiceResponse = user =>
        new SearchItemServiceResponse
        {
            Id = user.Id,
            Title = user.UserName,
            Description = user.Email
        };
}

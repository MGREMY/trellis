using MGremy.Platform.Caching;
using MGremy.Platform.Modules;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain.Users;
using Sandbox.Users.Abstractions;

namespace Sandbox.Users.Services;

public static class UsersServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddUsersServices()
        {
            return services
                .AddModuleOwnership<User>()
                .AddModuleCache()
                .AddScoped<IUserSync, UserSync>()
                .AddScoped<IUserIdByAuthId, UserIdByAuthId>()
                .AddScoped<IUserGetById, UserGetById>()
                .AddScoped<IUserList, UserList>()
                .AddScoped<IUserUpdate, UserUpdate>()
                .AddScoped<IUserDelete, UserDelete>();
        }
    }
}

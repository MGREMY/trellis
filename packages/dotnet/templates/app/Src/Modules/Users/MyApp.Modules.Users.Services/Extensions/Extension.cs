using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Caching.Abstractions.Extensions;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Modules.Users.Abstractions.Services;
using MyApp.Modules.Users.Services.Services;

namespace MyApp.Modules.Users.Services.Extensions;

public static class Extension
{
    extension(IModuleBuilder users)
    {
        /// <summary>Register the use cases of the module, and what they need from the host.</summary>
        public IModuleBuilder AddUsers()
        {
            users.Services
                .AddScoped<IUserGet, UserGet>()
                .AddScoped<IUserGetById, UserGetById>()
                .AddScoped<IUserGetIdByAuthId, UserGetIdByAuthId>()
                .AddScoped<IUserSearch, UserSearch>()
                .AddScoped<IUserDeleteById, UserDeleteById>()
                .AddScoped<IUserSync, UserSync>();

            return users.AddCache();
        }
    }
}

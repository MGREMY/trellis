using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Caching.Abstractions.Extensions;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Services.Services;

namespace MyApp.Modules.Roles.Services.Extensions;

public static class Extension
{
    extension(IModuleBuilder roles)
    {
        /// <summary>Register the use cases of the module, and what they need from the host.</summary>
        public IModuleBuilder AddRoles()
        {
            roles.Services
                .AddScoped<IRoleGet, RoleGet>()
                .AddScoped<IRoleGetById, RoleGetById>()
                .AddScoped<IRoleSearch, RoleSearch>()
                .AddScoped<IRoleCreate, RoleCreate>()
                .AddScoped<IRoleUpdate, RoleUpdate>()
                .AddScoped<IRoleDeleteById, RoleDeleteById>()
                .AddScoped<IRoleGetPermissions, RoleGetPermissions>()
                .AddScoped<IRoleSetPermission, RoleSetPermission>()
                .AddScoped<IRoleSetInclusion, RoleSetInclusion>()
                .AddScoped<IRoleSetUser, RoleSetUser>()
                .AddScoped<IUserGetPermissions, UserGetPermissions>()
                .AddScoped<IUserIsLastSuperadmin, UserIsLastSuperadmin>();

            return roles.AddCache();
        }
    }
}

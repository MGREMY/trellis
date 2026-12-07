using MGremy.Platform.Caching;
using MGremy.Platform.Modules;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;

namespace Sandbox.Roles.Services;

public static class RolesServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddRolesServices()
        {
            return services
                .AddModuleOwnership<Role>()
                .AddModuleOwnership<RoleInclusion>()
                .AddModuleOwnership<RolePermission>()
                .AddModuleOwnership<UserRole>()
                .AddModuleCache()
                .AddScoped<IUserPermissions, UserPermissions>()
                .AddScoped<IUserIsLastSuperadmin, UserIsLastSuperadmin>()
                .AddScoped<IUserRoleSet, UserRoleSet>()
                .AddScoped<IRoleList, RoleList>()
                .AddScoped<IRoleGetById, RoleGetById>()
                .AddScoped<IRoleListByUser, RoleListByUser>()
                .AddScoped<IRoleCreate, RoleCreate>()
                .AddScoped<IRoleUpdate, RoleUpdate>()
                .AddScoped<IRoleDelete, RoleDelete>()
                .AddScoped<IRolePermissionList, RolePermissionList>()
                .AddScoped<IRolePermissionSet, RolePermissionSet>()
                .AddScoped<IRoleInclusionSet, RoleInclusionSet>();
        }
    }
}

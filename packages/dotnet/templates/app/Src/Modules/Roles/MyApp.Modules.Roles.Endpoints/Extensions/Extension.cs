using MGremy.Platform.AspNetCore.Modules;
using MyApp.Modules.Roles.Endpoints.Endpoints;

namespace MyApp.Modules.Roles.Endpoints.Extensions;

public static class Extension
{
    extension(ModuleEndpointRouteBuilder roles)
    {
        /// <summary>Map the endpoints of the module, under <c>/roles</c>.</summary>
        public void MapRoles()
        {
            roles.MapRoleV1();
        }
    }
}

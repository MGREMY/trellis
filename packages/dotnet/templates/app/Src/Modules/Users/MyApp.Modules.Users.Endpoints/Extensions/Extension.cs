using MGremy.Platform.AspNetCore.Modules;
using MyApp.Modules.Users.Endpoints.Endpoints;

namespace MyApp.Modules.Users.Endpoints.Extensions;

public static class Extension
{
    extension(ModuleEndpointRouteBuilder users)
    {
        /// <summary>Map the endpoints of the module, under <c>/users</c>.</summary>
        public void MapUsers()
        {
            users.MapUserV1();
        }
    }
}

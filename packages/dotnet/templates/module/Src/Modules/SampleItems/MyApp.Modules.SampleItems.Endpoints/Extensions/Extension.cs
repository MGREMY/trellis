using MGremy.Platform.AspNetCore.Modules;

namespace MyApp.Modules.SampleItems.Endpoints.Extensions;

public static class Extension
{
    extension(ModuleEndpointRouteBuilder sampleItems)
    {
        /// <summary>Map the endpoints of the module, under <c>/sample-items</c>.</summary>
        public void MapSampleItems()
        {
        }
    }
}

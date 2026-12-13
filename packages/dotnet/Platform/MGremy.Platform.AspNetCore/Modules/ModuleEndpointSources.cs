using Microsoft.AspNetCore.Routing;

namespace MGremy.Platform.AspNetCore.Modules;

/// <summary>The endpoints of the application, known once <c>UseModules</c> is called.</summary>
internal sealed class ModuleEndpointSources
{
    public ICollection<EndpointDataSource>? DataSources { get; set; }
}

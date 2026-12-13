namespace MGremy.Platform.AspNetCore.Modules;

/// <summary>The endpoints of an active module, registered as a singleton until the application maps them.</summary>
internal sealed record ModuleEndpoints(string ModuleId, Action<ModuleEndpointRouteBuilder> Map);

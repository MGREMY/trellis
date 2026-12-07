namespace Sandbox.ServiceDefaults;

public static class ServiceDefaultConstant
{
    public const string HealthEndpointPath = "/health";
    public const string AliveEndpointPath = "/alive";

    /// <summary>Tag of the health checks run by the alive endpoint</summary>
    public const string LiveTag = "live";

    /// <summary>Name of the <c>ActivitySource</c> of Brighter, the message bus</summary>
    public const string BrighterTraceSource = "Paramore.Brighter";
}

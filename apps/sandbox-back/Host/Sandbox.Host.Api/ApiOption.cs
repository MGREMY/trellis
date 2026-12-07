namespace Sandbox.Host.Api;

/// <summary>The configuration of the API, except its modules (<c>Modules:{Module}</c>).</summary>
public sealed class ApiOption
{
    public const string SectionKey = "Api";

    public static readonly IReadOnlyList<string> RequiredKeys =
        ["Database:ConnectionString", "Cache:ConnectionString", "Auth:Authority", "Auth:Audience"];

    public ApiConnectionOption Database { get; set; } = new();

    public ApiConnectionOption Cache { get; set; } = new();

    public ApiAuthOption Auth { get; set; } = new();

    public ApiForwardedHeaderOption ForwardedHeaders { get; set; } = new();
}

public sealed class ApiConnectionOption
{
    public string ConnectionString { get; set; } = string.Empty;
}

public sealed class ApiAuthOption
{
    /// <summary>The realm issuing the access tokens.</summary>
    public string Authority { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;
}

public sealed class ApiForwardedHeaderOption
{
    /// <summary>The networks of the Gateway, in CIDR notation. Loopback is always trusted.</summary>
    public string[] KnownNetworks { get; set; } = [];
}

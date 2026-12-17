namespace MyApp.Host.Api;

/// <summary>
///     Configuration schema of the API, bound from the <see cref="SectionKey" /> section.
///     The modules have their own section: <c>Modules:{Module}</c>.
/// </summary>
public sealed class ApiOption
{
    public const string SectionKey = "Api";

    public ApiForwardedHeaderOption ForwardedHeaders { get; set; } = new();
    public ApiDatabaseOption Database { get; set; } = new();
    public ApiCacheOption Cache { get; set; } = new();
    public ApiAuthOption Auth { get; set; } = new();
}

public sealed class ApiForwardedHeaderOption
{
    /// <summary>
    ///     Networks of the trusted proxies (the Gateway), in CIDR notation. Loopback is always trusted.
    /// </summary>
    public string[] KnownNetworks { get; set; } = [];
}

public sealed class ApiDatabaseOption
{
    public string ConnectionString { get; set; } = string.Empty;
}

public sealed class ApiCacheOption
{
    public string ConnectionString { get; set; } = string.Empty;
}

public sealed class ApiAuthOption
{
    /// <summary>Address of the realm issuing the access tokens.</summary>
    public string Authority { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;
}

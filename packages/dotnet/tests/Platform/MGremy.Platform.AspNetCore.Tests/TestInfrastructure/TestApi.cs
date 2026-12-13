using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.Modules;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

/// <summary>An API on a test server, composed the way a host composes it: authentication, current user, modules.</summary>
public sealed class TestApi : IAsyncDisposable
{
    private readonly WebApplication _app;

    public HttpClient Client { get; }

    public IServiceProvider Services => _app.Services;

    public TestUserCalls UserCalls { get; }

    private TestApi(WebApplication app, TestUserCalls userCalls)
    {
        _app = app;
        UserCalls = userCalls;
        Client = app.GetTestClient();
    }

    /// <summary>Builds and starts the API.</summary>
    /// <param name="modules">The modules of the host.</param>
    /// <param name="settings">Configuration, such as <c>Modules:Alpha:Enabled</c>.</param>
    /// <param name="environment">The environment of the host.</param>
    /// <param name="configureBuilder">Registers what the application registers itself.</param>
    /// <param name="configureApp">Adds what the application adds after <c>UseModules</c>.</param>
    /// <param name="useModules">Whether the application calls <c>UseModules</c>.</param>
    public static async Task<TestApi> StartAsync(
        Action<ModuleDeclarations> modules,
        IReadOnlyDictionary<string, string?>? settings = null,
        string environment = "Production",
        Action<WebApplicationBuilder>? configureBuilder = null,
        Action<WebApplication>? configureApp = null,
        bool useModules = true)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(settings ?? new Dictionary<string, string?>());

        var userCalls = new TestUserCalls();
        builder.Services.AddSingleton(userCalls);
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, TestCurrentUser>();
        builder.Services
            .AddAuthentication(TestAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(TestAuthenticationHandler.SchemeName, null);

        configureBuilder?.Invoke(builder);
        builder.AddModules(modules);

        var app = builder.Build();
        if (useModules)
            app.UseModules();
        configureApp?.Invoke(app);

        try
        {
            await app.StartAsync();
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }

        return new TestApi(app, userCalls);
    }

    /// <summary>Builds the API without starting it, to check what the host refuses.</summary>
    public static async Task<Exception> StartExpectingFailureAsync(
        Action<ModuleDeclarations> modules,
        IReadOnlyDictionary<string, string?>? settings = null,
        bool useModules = true)
    {
        try
        {
            await using var api = await StartAsync(modules, settings, useModules: useModules);
        }
        catch (Exception exception)
        {
            return exception;
        }

        throw new InvalidOperationException("The API started.");
    }

    public static Dictionary<string, string?> Enabled(params string[] ids)
    {
        return ids.ToDictionary(x => $"Modules:{char.ToUpperInvariant(x[0])}{x[1..]}:Enabled", string? (_) => "true");
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }
}

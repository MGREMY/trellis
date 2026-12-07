using System.Net.Http.Json;
using MGremy.Platform.Caching;
using MGremy.Platform.Messaging.Brighter;
using MGremy.Platform.Realtime.Redis;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Host.Worker;
using Sandbox.Tests.Shared.Containers;

namespace Sandbox.Modules.Tests.TestInfrastructure;

/// <summary>The real API and the modules of the Worker, on a database of their own. The queues are in memory.</summary>
public sealed class SandboxApp : IAsyncDisposable
{
    public IServiceProvider ApiServices => _api.Services;

    public IServiceProvider WorkerServices => _worker.Services;

    public TestServer Server => _api.Server;

    private readonly ApiFactory _api;
    private readonly IHost _worker;

    private SandboxApp(ApiFactory api, IHost worker)
    {
        _api = api;
        _worker = worker;
    }

    public static async Task<SandboxApp> StartAsync(ContainersFixture containers, params (string Key, string Value)[] settings)
    {
        await containers.EnsureStartedAsync();

        var database = new NpgsqlConnectionStringBuilder(containers.DatabaseConnectionString)
        {
            Database = $"sandbox_{Guid.NewGuid():N}",
        }.ConnectionString;
        await using (var services = new ServiceCollection().AddPersistence(database).BuildServiceProvider())
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            await Superadmin.EnsureCreatedAsync(db);
        }

        Dictionary<string, string?> configuration = new()
        {
            ["Modules:Blogs:Enabled"] = "true",
            ["Modules:Posts:Enabled"] = "true",
            ["Api:Database:ConnectionString"] = database,
            ["Api:Cache:ConnectionString"] = containers.CacheConnectionString,
            ["Api:Auth:Authority"] = "https://auth.test/realms/sandbox",
            ["Api:Auth:Audience"] = "sandbox-back",
        };
        foreach (var (key, value) in settings) configuration[key] = value;

        var api = new ApiFactory(configuration);
        try
        {
            _ = api.Server;

            var builder = Microsoft.Extensions.Hosting.Host.CreateEmptyApplicationBuilder(null);
            builder.Configuration.AddInMemoryCollection(configuration);
            builder.Services
                .AddPersistence(database)
                .AddInMemoryMessaging<AppDbContext>(database)
                .AddRedisCaching(containers.CacheConnectionString)
                .AddRedisRealtimeSignal(containers.CacheConnectionString)
                .AddSingleton(TimeProvider.System);
            builder.AddWorkerModules();
            var worker = builder.Build();
            await worker.StartAsync();

            return new SandboxApp(api, worker);
        }
        catch
        {
            await api.DisposeAsync();
            throw;
        }
    }

    public HttpClient CreateClient(string? sub = null)
    {
        var client = _api.CreateClient();
        if (sub is not null) client.DefaultRequestHeaders.Add(TestAuthHandler.Header, sub);

        return client;
    }

    /// <summary>Signs in a new user, as the Gateway does. The first one becomes a superadmin.</summary>
    public async Task<TestUser> SignInAsync(CancellationToken ct)
    {
        var sub = $"user-{Guid.NewGuid():N}";
        var client = CreateClient(sub);
        (await client.PostAsync("/users/sync", null, ct)).EnsureSuccessStatusCode();
        var id = (await client.GetFromJsonAsync<IdResponse>("/users/me", ct))!.Id;

        return new TestUser(id, sub, client);
    }

    public async ValueTask DisposeAsync()
    {
        await _worker.StopAsync();
        _worker.Dispose();
        await _api.DisposeAsync();
    }

    private sealed class ApiFactory(Dictionary<string, string?> configuration) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            foreach (var (key, value) in configuration) builder.UseSetting(key, value);

            builder.ConfigureTestServices(services => services
                .AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, null));
        }
    }
}

public sealed record TestUser(Guid Id, string Sub, HttpClient Client);

public sealed record IdResponse(Guid Id);

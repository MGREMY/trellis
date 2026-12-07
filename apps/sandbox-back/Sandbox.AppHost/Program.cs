using Microsoft.Extensions.Configuration;

// Back only: the front is a separate process, started with `pnpm exec nx serve sandbox-front -c gateway`.
// Never add the front here (no AddNpmApp / AddJavaScriptApp / AddViteApp).
const int keycloakPort = 8080;
const string authority = "http://localhost:8080/realms/sandbox";
const string audience = "sandbox-back";
const string frontAddress = "http://localhost:4300";

var builder = DistributedApplication.CreateBuilder(args);

// Development values, in appsettings.Development.json
var password = builder.AddParameter("password", secret: true);
var gatewaySecret = builder.AddParameter("gateway-client-secret", secret: true);

var database = builder.AddPostgres("postgres", password: password).WithDataVolume().AddDatabase("database", "sandbox");
var rabbitMq = builder.AddRabbitMQ("rabbitmq", password: password).WithManagementPlugin();
var redis = builder.AddRedis("redis", password: password);

var keycloak = builder.AddKeycloak("keycloak", keycloakPort, adminPassword: password)
    .WithDataVolume()
    .WithRealmImport("./Keycloak")
    .WithEnvironment("SANDBOX_BFF_CLIENT_SECRET", gatewaySecret)
    .WithEnvironment("SANDBOX_USER_PASSWORD", password);

// No HTTPS between local processes: the development certificate is not always trusted
#pragma warning disable ASPIRECERTIFICATES001
redis.WithoutHttpsCertificate();
keycloak.WithoutHttpsCertificate();
#pragma warning restore ASPIRECERTIFICATES001

var migrator = builder.AddDotnetProject("migrator", "../Host/Sandbox.Host.Migrator/Sandbox.Host.Migrator.csproj")
    .WithEnvironment("Migrator__Database__ConnectionString", database)
    .WaitFor(database);

var worker = builder.AddDotnetProject("worker", "../Host/Sandbox.Host.Worker/Sandbox.Host.Worker.csproj")
    .WithEnvironment("Worker__Database__ConnectionString", database)
    .WithEnvironment("Worker__Cache__ConnectionString", redis)
    .WithEnvironment("Worker__MessageBroker__ConnectionString", rabbitMq)
    .WaitFor(redis)
    .WaitFor(rabbitMq)
    .WaitForCompletion(migrator);

var api = builder.AddDotnetProject("api", "../Host/Sandbox.Host.Api/Sandbox.Host.Api.csproj")
    .WithEnvironment("Api__Database__ConnectionString", database)
    .WithEnvironment("Api__Cache__ConnectionString", redis)
    .WithEnvironment("Api__Auth__Authority", authority)
    .WithEnvironment("Api__Auth__Audience", audience)
    .WithHttpHealthCheck("/health")
    .WaitFor(redis)
    .WaitForCompletion(migrator);

var gateway = builder.AddDotnetProject("gateway", "../Host/Sandbox.Host.Gateway/Sandbox.Host.Gateway.csproj")
    .WithEnvironment("Gateway__Cache__ConnectionString", redis)
    .WithEnvironment("Gateway__Auth__Authority", authority)
    .WithEnvironment("Gateway__Auth__ClientId", "sandbox-bff")
    .WithEnvironment("Gateway__Auth__ClientSecret", gatewaySecret)
    .WithEnvironment("Gateway__Auth__Audience", audience)
    .WithEnvironment("Gateway__Auth__Scopes__0", "openid")
    .WithEnvironment("Gateway__Auth__Scopes__1", "profile")
    .WithEnvironment("Gateway__Auth__Scopes__2", "email")
    .WithEnvironment("Gateway__Session__IdleTimeout", "00:30:00")
    .WithEnvironment("Gateway__Clusters__back", api.GetEndpoint("http"))
    .WithEnvironment("Gateway__Clusters__front", frontAddress)
    .WithUrlForEndpoint("http", url => url.Url = "/app/")
    .WithHttpHealthCheck("/health")
    .WaitFor(api)
    .WaitFor(keycloak);

// Called by the Keycloak container: the address is the one of the container network, not of the browser
keycloak.WithEnvironment(
    "SANDBOX_BFF_BACKCHANNEL_URL",
    ReferenceExpression.Create($"{gateway.GetEndpoint("http")}/bff/backchannel"));

// The API and the Worker must have the same modules: they are configured once, in appsettings.json
foreach (var (key, value) in builder.Configuration.GetSection("Modules").AsEnumerable())
    if (value is not null)
    {
        api.WithEnvironment(key.Replace(":", "__"), value);
        worker.WithEnvironment(key.Replace(":", "__"), value);
    }

builder.Build().Run();

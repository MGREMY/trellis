using Sandbox.Host.Gateway.Endpoints;
using Sandbox.Host.Gateway.Extension.Configuration;
using Sandbox.ServiceDefaults;
using Sandbox.ServiceDefaults.Http;

var builder = WebApplication.CreateBuilder(args);

builder
    .AddHttpServiceDefaults()
    .AddAppOptions()
    .AddAppForwardedHeaders()
    .AddAppSession()
    .AddAppAuthentication()
    .AddAppAuthorization()
    .AddAppReverseProxy();

var app = builder.Build();

app
    .UseAppForwardedHeaders()
    .UseAppAuthentication()
    .UseAppAuthorization()
    .MapDefaultEndpoint(ServiceDefaultConstant.HealthEndpointPath, ServiceDefaultConstant.AliveEndpointPath)
    .UseAppBffEndpoints()
    .UseAppReverseProxy();

app.Run();

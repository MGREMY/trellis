using MyApp.Host.Gateway.Endpoints;
using MyApp.Host.Gateway.Extension.Configuration;
using ServiceDefaults.Http;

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
    .MapDefaultEndpoint()
    .UseAppBffEndpoints()
    .UseAppReverseProxy();

app.Run();

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Rewrite;
using Sandbox.Host.Gateway.ReverseProxy;
using Yarp.ReverseProxy.Configuration;

namespace Sandbox.Host.Gateway.Extension.Configuration;

public static class ReverseProxyConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddAppReverseProxy()
        {
            builder.Configuration
                .AddJsonFile(GatewayConstant.ReverseProxyConfigPath, optional: false, reloadOnChange: false);

            builder.Services.AddReverseProxy()
                .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
                .AddTransforms<AccessTokenTransformProvider>();

            builder.Services.AddSingleton<IProxyConfigFilter, ClusterAddressConfigFilter>();

            return builder;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication UseAppReverseProxy()
        {
            app.UseRewriter(new RewriteOptions().AddRedirect(
                regex: $"^{GatewayConstant.FrontHomePath.Trim('/')}$",
                replacement: GatewayConstant.FrontHomePath));
            
            app.MapReverseProxy(proxy =>
            {
                proxy.Use(async (context, next) =>
                {
                    var metadata = context.GetReverseProxyFeature().Route.Config.Metadata;

                    if (metadata?.ContainsKey(GatewayConstant.Metadata.RequireCsrf) is true
                        && !AuthenticationConfiguration.IsBearer(context.Request)
                        && await IsForgedAsync(context))
                    {
                        await TypedResults.Problem(
                                statusCode: StatusCodes.Status403Forbidden,
                                extensions: new Dictionary<string, object?>
                                    { ["code"] = GatewayConstant.Csrf.InvalidCode })
                            .ExecuteAsync(context);

                        return;
                    }

                    await next();
                });

                proxy.Use((context, next) =>
                {
                    var attachesToken = context.GetReverseProxyFeature()
                        .Route.Config.Metadata?.ContainsKey(GatewayConstant.Metadata.AttachToken) is true;

                    // Expired token and Keycloak unreachable: temporary outage, the API is not called (addendum §4)
                    if (attachesToken && context.Items.ContainsKey(GatewayConstant.Items.TokenUnavailable))
                    {
                        context.Response.StatusCode = StatusCodes.Status502BadGateway;
                        return Task.CompletedTask;
                    }

                    return next();
                });

                proxy.UseSessionAffinity();
                proxy.UseLoadBalancing();
                proxy.UsePassiveHealthChecks();
            });

            return app;
        }
    }

    /// <summary>
    /// A browser cannot add the CSRF header to a WebSocket handshake: the session cookie is its only credential. But it
    /// always sends <c>Origin</c>, so another origin is a page of another site (or of a sibling site sharing the cookie)
    /// opening the socket on behalf of the user.
    /// </summary>
    private static async Task<bool> IsForgedAsync(HttpContext context)
    {
        if (!IsWebSocket(context))
            return !await context.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(context);

        var request = context.Request;

        return request.Headers.Origin.ToString() is { Length: > 0 } origin
               && !origin.Equals($"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The handshake is a GET over HTTP/1.1 and an extended CONNECT over HTTP/2. The method counts: an <c>Upgrade</c>
    /// header on a POST must not exempt it from the CSRF check.
    /// </summary>
    private static bool IsWebSocket(HttpContext context) =>
        context.Features.Get<IHttpExtendedConnectFeature>() is { IsExtendedConnect: true, Protocol: "websocket" }
        || (HttpMethods.IsGet(context.Request.Method)
            && context.Request.Headers.Upgrade.Any(x => x?.Contains("websocket", StringComparison.OrdinalIgnoreCase) is true));
}

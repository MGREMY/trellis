using Microsoft.AspNetCore.HttpOverrides;

namespace Sandbox.Host.Api.Extension;

internal static class ForwardedHeaderConfiguration
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddAppForwardedHeaders(ApiForwardedHeaderOption option)
        {
            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.All;

                foreach (var network in option.KnownNetworks)
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            });

            return builder;
        }
    }
}

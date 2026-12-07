using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Sandbox.Host.Api.Extension;

internal static class AuthenticationConfiguration
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddAppAuthentication(ApiAuthOption option)
        {
            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = option.Authority;
                    options.Audience = option.Audience;
                    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
                    // The claims keep the names of the token: sub, preferred_username, email
                    options.MapInboundClaims = false;
                });

            return builder;
        }
    }
}

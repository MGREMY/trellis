using MGremy.Platform.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;

namespace MyApp.Host.Api.Extension.Configuration;

public static class AuthenticationConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddAppAuthentication()
        {
            var isDevelopment = builder.Environment.IsDevelopment();

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.RequireHttpsMetadata = !isDevelopment;
                    // The claims keep the names of the token: sub, preferred_username, email
                    options.MapInboundClaims = false;
                });

            builder.Services
                .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<ApiOption>>((options, apiOptions) =>
                {
                    options.Authority = apiOptions.Value.Auth.Authority;
                    options.Audience = apiOptions.Value.Auth.Audience;
                });

            builder.Services
                .AddHttpContextAccessor()
                .AddScoped<ICurrentUser, CurrentUser>();

            return builder;
        }
    }
}

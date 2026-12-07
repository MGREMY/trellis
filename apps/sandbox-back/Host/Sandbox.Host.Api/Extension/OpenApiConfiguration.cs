using MGremy.Platform.Abstractions.Modules;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace Sandbox.Host.Api.Extension;

/// <summary>The documentation of the API, with one document for each active module. Development only.</summary>
internal static class OpenApiConfiguration
{
    private const string SecurityScheme = "keycloak";
    private const string ScalarClientId = "sandbox-scalar";

    private static readonly string[] Scopes = ["openid", "profile", "email"];

    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddAppOpenApi(ApiAuthOption option)
        {
            builder.Services.ConfigureAll<OpenApiOptions>(options => options.AddDocumentTransformer((document, _, _) =>
            {
                AddSecurity(document, option.Authority.TrimEnd('/'));

                return Task.CompletedTask;
            }));

            return builder;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication MapAppOpenApi()
        {
            if (!app.Environment.IsDevelopment()) return app;

            var modules = app.Services.GetRequiredService<IModuleState>().ActiveModules;

            app.MapOpenApi();
            app.MapScalarApiReference(options => options
                .AddDocuments(modules.Select(x => x.Id))
                .AddPreferredSecuritySchemes(SecurityScheme)
                .AddAuthorizationCodeFlow(SecurityScheme, flow =>
                {
                    flow.ClientId = ScalarClientId;
                    flow.Pkce = Pkce.Sha256;
                    flow.SelectedScopes = Scopes;
                }));

            return app;
        }
    }

    private static void AddSecurity(OpenApiDocument document, string authority)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SecurityScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Flows = new OpenApiOAuthFlows
            {
                AuthorizationCode = new OpenApiOAuthFlow
                {
                    AuthorizationUrl = new Uri($"{authority}/protocol/openid-connect/auth"),
                    TokenUrl = new Uri($"{authority}/protocol/openid-connect/token"),
                    Scopes = Scopes.ToDictionary(x => x, _ => string.Empty),
                },
            },
        };
        document.Security =
        [
            new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(SecurityScheme, document)] = [] },
        ];
    }
}

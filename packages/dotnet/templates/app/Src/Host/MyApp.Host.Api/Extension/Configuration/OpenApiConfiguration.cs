using Microsoft.AspNetCore.OpenApi;
using MyApp.Host.Api.Extension.OpenApi;
using Scalar.AspNetCore;

namespace MyApp.Host.Api.Extension.Configuration;

public static class OpenApiConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Add the sign-in to the OpenAPI documents. <c>AddModules</c> creates them, one for each API version.
        /// </summary>
        public TBuilder AddAppOpenApi()
        {
            builder.Services.ConfigureAll<OpenApiOptions>(options =>
            {
                options.AddDocumentTransformer<KeycloakSecuritySchemeTransformer>();
            });

            return builder;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>Map the documents and Scalar, in development only.</summary>
        public WebApplication UseAppOpenApi()
        {
            if (!app.Environment.IsDevelopment()) return app;

            app.MapOpenApi().WithDocumentPerVersion();
            app.MapScalarApiReference(options =>
            {
                var descriptions = app.DescribeApiVersions();

                for (var i = 0; i < descriptions.Count; i++)
                {
                    var description = descriptions[i];
                    var isDefault = i == descriptions.Count - 1;

                    // The version selected when Scalar opens: the latest one
                    options.AddDocument(description.GroupName, description.GroupName, isDefault: isDefault);
                }

                options
                    .AddPreferredSecuritySchemes(ApiConstant.OpenApi.SecurityScheme)
                    .AddAuthorizationCodeFlow(ApiConstant.OpenApi.SecurityScheme, flow =>
                    {
                        flow.ClientId = ApiConstant.OpenApi.ScalarClientId;
                        flow.Pkce = Pkce.Sha256;
                        flow.SelectedScopes = ApiConstant.OpenApi.Scopes;
                    });
            });

            return app;
        }
    }
}

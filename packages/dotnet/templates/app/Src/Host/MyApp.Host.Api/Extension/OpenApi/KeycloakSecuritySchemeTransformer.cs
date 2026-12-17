using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace MyApp.Host.Api.Extension.OpenApi;

/// <summary>
///     Declares the Keycloak OAuth2 security scheme (authorization code + PKCE) used by Scalar's "Authorize" button.
/// </summary>
internal sealed class KeycloakSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    private readonly IOptions<ApiOption> _options;

    public KeycloakSecuritySchemeTransformer(IOptions<ApiOption> options)
    {
        _options = options;
    }

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken ct)
    {
        var authority = _options.Value.Auth.Authority.TrimEnd('/');

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[ApiConstant.OpenApi.SecurityScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Flows = new OpenApiOAuthFlows
            {
                AuthorizationCode = new OpenApiOAuthFlow
                {
                    AuthorizationUrl = new Uri($"{authority}/protocol/openid-connect/auth"),
                    TokenUrl = new Uri($"{authority}/protocol/openid-connect/token"),
                    Scopes = ApiConstant.OpenApi.Scopes.ToDictionary(x => x, _ => string.Empty)
                }
            }
        };
        document.Security =
        [
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(ApiConstant.OpenApi.SecurityScheme, document)] = []
            }
        ];

        return Task.CompletedTask;
    }
}

namespace AppHost.Extension;

public static class KeycloakContainer
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IDistributedApplicationBuilder
    {
        public IResourceBuilder<KeycloakResource> AddKeycloakContainer(
            IResourceBuilder<ParameterResource> password,
            IResourceBuilder<ParameterResource> gatewayClientSecret)
        {
            var keycloak = builder
                .AddKeycloak("keycloak", AppHostConstant.Port.Keycloak, adminPassword: password)
                .WithDataVolume()
                // Only imported when the realm does not exist: delete the volume to import it again
                .WithRealmImport("./Configuration/Keycloak/Realm")
                .WithEnvironment("USER_PASSWORD", password)
                .WithEnvironment("BFF_CLIENT_SECRET", gatewayClientSecret);

            // No TLS between local processes: the development certificate is not always trusted
#pragma warning disable ASPIRECERTIFICATES001
            keycloak.WithoutHttpsCertificate();
#pragma warning restore ASPIRECERTIFICATES001

            return keycloak;
        }
    }
}

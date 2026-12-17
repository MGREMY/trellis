namespace AppHost;

/// <summary>
///     The ports are fixed: each host can also be started alone, with its <c>appsettings.Development.json</c>.
/// </summary>
public static class AppHostConstant
{
    public const string DatabaseName = "myApp";
    public const string FrontAddress = "http://localhost:4200";

    public static class Port
    {
        public const int Postgres = 5433;
        public const int Redis = 6379;
        public const int RabbitMq = 5672;
        public const int Keycloak = 8080;
    }

    public static class Auth
    {
        public const string Authority = "http://localhost:8080/realms/myApp";
        public const string Audience = "myApp-back";
        public const string GatewayClientId = "myApp-bff";
    }
}

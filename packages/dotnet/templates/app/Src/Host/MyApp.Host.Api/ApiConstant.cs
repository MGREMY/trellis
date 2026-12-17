namespace MyApp.Host.Api;

public static class ApiConstant
{
    public static class Error
    {
        public const string InvalidPaginationRequest = "invalid_pagination_request";
    }

    public static class OpenApi
    {
        public const string SecurityScheme = "Keycloak";
        public const string ScalarClientId = "myApp-scalar";

        public static readonly string[] Scopes = ["openid", "profile", "email"];
    }
}

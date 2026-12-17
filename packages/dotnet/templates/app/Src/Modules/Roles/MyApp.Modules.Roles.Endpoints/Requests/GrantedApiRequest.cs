namespace MyApp.Modules.Roles.Endpoints.Requests;

/// <summary>Gives or takes back a permission, the permissions of another role, or the role of a user.</summary>
public sealed record GrantedApiRequest(bool Granted);

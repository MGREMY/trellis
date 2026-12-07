namespace Sandbox.Roles.Endpoints;

/// <summary>Gives or removes a permission, an included role or the role of a user.</summary>
public sealed record GrantedApiRequest(bool Granted);

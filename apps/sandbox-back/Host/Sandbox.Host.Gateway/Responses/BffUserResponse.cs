namespace Sandbox.Host.Gateway.Responses;

public sealed record BffUserResponse(
    string Sub,
    string? Name,
    string? Email,
    string LogoutUrl);

namespace Sandbox.Users.Abstractions;

public sealed record UserServiceResponse(Guid Id, string UserName, string Email, DateTimeOffset CreatedAtUtc, uint Version);

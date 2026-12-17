namespace MyApp.Modules.Users.Contracts;

/// <summary>Event: a user was deleted, and cannot sign in any more.</summary>
public sealed record UserDeleted(Guid UserId);

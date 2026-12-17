namespace MyApp.Modules.Users.Contracts;

/// <summary>Event: a user signed in for the first time.</summary>
public sealed record UserCreated(Guid UserId);

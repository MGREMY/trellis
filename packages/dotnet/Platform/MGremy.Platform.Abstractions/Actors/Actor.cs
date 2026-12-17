namespace MGremy.Platform.Abstractions.Actors;

/// <summary>
///     An action started by a signed-in user.
/// </summary>
/// <param name="UserId">The identifier of the user.</param>
public sealed record UserActor(Guid UserId);

/// <summary>
///     An action started by the application itself, such as a scheduled task.
/// </summary>
/// <param name="Name">A name identifying the origin, for logs and audit.</param>
public sealed record SystemActor(string Name);

/// <summary>
///     An action started by a caller that is not identified.
/// </summary>
public sealed record AnonymousActor;

/// <summary>
///     Who started the current action: a user, the system or an anonymous caller.
/// </summary>
public union Actor(UserActor, SystemActor, AnonymousActor);

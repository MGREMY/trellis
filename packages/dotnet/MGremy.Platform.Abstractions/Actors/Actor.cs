namespace MGremy.Platform.Abstractions.Actors;

/// <summary>
///     Who started the current action: a user, the system or an anonymous caller.
/// </summary>
public union Actor(UserActor, SystemActor, AnonymousActor);

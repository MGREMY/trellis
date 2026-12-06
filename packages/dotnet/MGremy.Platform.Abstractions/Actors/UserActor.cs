namespace MGremy.Platform.Abstractions.Actors;

/// <summary>
///     An action started by a signed-in user.
/// </summary>
/// <param name="UserId">The identifier of the user.</param>
public sealed record UserActor(Guid UserId);

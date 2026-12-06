namespace MGremy.Platform.Abstractions.Actors;

/// <summary>
///     An action started by the application itself, such as a scheduled task.
/// </summary>
/// <param name="Name">A name identifying the origin, for logs and audit.</param>
public sealed record SystemActor(string Name);

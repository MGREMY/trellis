namespace MGremy.Platform.Abstractions.Actors;

/// <summary>
///     Gives the actor of the action being run, whether it comes from an HTTP request or from a message.
/// </summary>
public interface ICurrentActor
{
    /// <summary>Gets the actor of the current action.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The actor.</returns>
    Task<Actor> GetAsync(CancellationToken ct = default);
}

using MGremy.Platform.Abstractions.Actors;

namespace MGremy.Platform.Actors;

/// <summary>
///     The actor of the current scope in a host without HTTP, such as a Worker: <see cref="AnonymousActor" /> until the code
///     starting the action sets who it is, for instance <see cref="SystemActor" /> for a scheduled task.
/// </summary>
/// <remarks>
///     <c>AddModules</c> registers it as the scoped <see cref="ICurrentActor" /> of the host. An ASP.NET Core host replaces
///     it with the actor of the request.
/// </remarks>
public sealed class ActorContext : ICurrentActor
{
    private Task<Actor> _actor = Task.FromResult<Actor>(new AnonymousActor());

    /// <summary>Sets the actor of the current scope.</summary>
    /// <param name="actor">The actor, which <see cref="GetAsync" /> returns from now on.</param>
    public void Set(Actor actor)
    {
        _actor = Task.FromResult(actor);
    }

    /// <inheritdoc />
    public Task<Actor> GetAsync(CancellationToken ct = default)
    {
        return _actor;
    }
}

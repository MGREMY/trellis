using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.AspNetCore.Authorization;

namespace MGremy.Platform.AspNetCore.Actors;

/// <summary>
///     The actor of an HTTP request, resolved once: the user, or an anonymous caller.
/// </summary>
internal sealed class HttpCurrentActor : ICurrentActor
{
    private readonly ICurrentUser _user;
    private Task<Actor>? _actor;

    public HttpCurrentActor(ICurrentUser user)
    {
        _user = user;
    }

    public Task<Actor> GetAsync(CancellationToken ct = default)
    {
        return _actor ??= ResolveAsync(ct);
    }

    private async Task<Actor> ResolveAsync(CancellationToken ct)
    {
        return await _user.GetIdAsync(ct) is { } id ? new UserActor(id) : new AnonymousActor();
    }
}

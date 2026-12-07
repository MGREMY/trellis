using MGremy.Platform.Abstractions.Actors;

namespace MGremy.Platform.Messaging.Brighter;

/// <summary>The actor in the <c>initiated-by</c> header: <c>user:{id}</c>, <c>system:{name}</c> or <c>anonymous</c>.</summary>
internal static class InitiatedBy
{
    private const string User = "user:";
    private const string System = "system:";
    private const string Anonymous = "anonymous";

    public static string Format(Actor actor)
    {
        return actor switch
        {
            UserActor user => $"{User}{user.UserId}",
            SystemActor system => $"{System}{system.Name}",
            AnonymousActor => Anonymous,
        };
    }

    public static bool TryParse(string? header, out Actor actor)
    {
        actor = new AnonymousActor();

        if (header is null) return false;
        if (header == Anonymous) return true;

        if (header.StartsWith(User, StringComparison.Ordinal) && Guid.TryParse(header.AsSpan(User.Length), out var id))
            actor = new UserActor(id);
        else if (header.StartsWith(System, StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(header[System.Length..]))
            actor = new SystemActor(header[System.Length..]);
        else
            return false;

        return true;
    }
}

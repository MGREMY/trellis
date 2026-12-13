using MGremy.Platform.Abstractions.Actors;

namespace MGremy.Platform.Messaging.Actors;

/// <summary>
///     The actor who started a chain of messages, as a message carries it: <c>user:{id}</c>, <c>system:{name}</c> or
///     <c>anonymous</c>. The handlers of a message run as this actor.
/// </summary>
internal static class InitiatedBy
{
    public static string Format(Actor actor)
    {
        return actor switch
        {
            UserActor user => $"{MessagingConstants.UserActor}{user.UserId}",
            SystemActor system => $"{MessagingConstants.SystemActor}{system.Name}",
            AnonymousActor => MessagingConstants.AnonymousActor,
        };
    }

    public static bool TryParse(string? value, out Actor actor)
    {
        actor = new AnonymousActor();

        switch (value)
        {
            case MessagingConstants.AnonymousActor:
                return true;

            case not null when value.StartsWith(MessagingConstants.UserActor, StringComparison.Ordinal)
                               && Guid.TryParse(value.AsSpan(MessagingConstants.UserActor.Length), out var userId):
                actor = new UserActor(userId);
                return true;

            case not null when value.StartsWith(MessagingConstants.SystemActor, StringComparison.Ordinal)
                               && !string.IsNullOrWhiteSpace(value[MessagingConstants.SystemActor.Length..]):
                actor = new SystemActor(value[MessagingConstants.SystemActor.Length..]);
                return true;

            default:
                return false;
        }
    }
}

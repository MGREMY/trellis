namespace MGremy.Platform.Messaging;

internal static class MessagingConstants
{
    /// <summary>The source of the traces of the handling of a message, to add to OpenTelemetry.</summary>
    public const string ActivitySourceName = "MGremy.Platform.Messaging";

    /// <summary>How many times a failed message is tried again before it goes to the error queue.</summary>
    public const int Retries = 3;

    /// <summary>The most messages a Worker claims from the outbox at once.</summary>
    public const int BatchSize = 100;

    /// <summary>The prefix of a user in the <c>initiated-by</c> of a message: <c>user:{id}</c>.</summary>
    public const string UserActor = "user:";

    /// <summary>The prefix of the system in the <c>initiated-by</c> of a message: <c>system:{name}</c>.</summary>
    public const string SystemActor = "system:";

    /// <summary>An anonymous caller in the <c>initiated-by</c> of a message.</summary>
    public const string AnonymousActor = "anonymous";

    /// <summary>The time between two tries of a failed message.</summary>
    public static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    /// <summary>The time a Worker waits before looking again at an empty outbox.</summary>
    public static readonly TimeSpan SendInterval = TimeSpan.FromSeconds(1);

    /// <summary>How long a Worker holds the messages it claimed, before another one can send them.</summary>
    public static readonly TimeSpan ClaimDuration = TimeSpan.FromSeconds(30);

    /// <summary>The time between two cleanings of the inbox.</summary>
    public static readonly TimeSpan InboxCleanInterval = TimeSpan.FromHours(1);

    /// <summary>How long the inbox remembers a handled message, to ignore it if delivered again.</summary>
    public static readonly TimeSpan InboxRetention = TimeSpan.FromDays(30);
}

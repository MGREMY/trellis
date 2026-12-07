namespace MGremy.Platform.Messaging.Brighter;

internal static class MessagingSetup
{
    public const string Schema = "messaging";

    public const string OutboxTable = "outbox";

    public const string InitiatedByHeader = "initiated-by";

    /// <summary>The exchange of the error queues. The dot keeps it apart from the module exchanges: an id has none.</summary>
    public const string ErrorExchange = "messaging.errors";

    /// <summary>How many times a failed message is tried again before it goes to the error queue.</summary>
    public const int Retries = 3;

    public static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    public static readonly string[] Tables = [OutboxTable, "inbox", "known_queues"];

    public static string ErrorQueue(string queue)
    {
        return $"{queue}.errors";
    }
}

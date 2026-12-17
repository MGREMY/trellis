namespace MGremy.Platform.Messaging.Abstractions;

internal static class MessagingAbstractionsConstants
{
    /// <summary>The section of the module configuration that tunes a handler: <c>Consumers:BlogArchived:Parallelism</c>.</summary>
    public const string ConsumersSection = "Consumers";

    /// <summary>The setting giving how many messages of a queue are handled at the same time.</summary>
    public const string ParallelismKey = "Parallelism";

    /// <summary>How many messages of a queue are handled at the same time when the configuration says nothing.</summary>
    public const int DefaultParallelism = 1;
}

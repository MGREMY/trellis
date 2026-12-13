namespace MGremy.Platform.Messaging;

/// <summary>
///     How a Worker sends the messages of the outbox and handles those of its queues.
/// </summary>
public sealed class MessagingOption
{
    /// <summary>Gets or sets how many times a failed message is tried again before it goes to the error queue, 0 or more.</summary>
    public int Retries { get; set; } = MessagingConstants.Retries;

    /// <summary>Gets or sets the time between two tries of a failed message.</summary>
    public TimeSpan RetryDelay { get; set; } = MessagingConstants.RetryDelay;

    /// <summary>Gets or sets the time a Worker waits before looking again at an empty outbox.</summary>
    public TimeSpan SendInterval { get; set; } = MessagingConstants.SendInterval;

    /// <summary>Gets or sets the most messages a Worker claims from the outbox at once, 1 or more.</summary>
    public int BatchSize { get; set; } = MessagingConstants.BatchSize;

    /// <summary>
    ///     Gets or sets how long a Worker holds the messages it claimed: if it stops before sending them, another Worker
    ///     sends them after this time. Longer than the sending of a batch.
    /// </summary>
    public TimeSpan ClaimDuration { get; set; } = MessagingConstants.ClaimDuration;

    /// <summary>
    ///     Gets or sets how long the inbox remembers a handled message. A message delivered again after it is handled
    ///     again.
    /// </summary>
    public TimeSpan InboxRetention { get; set; } = MessagingConstants.InboxRetention;
}

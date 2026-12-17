namespace MGremy.Platform.Messaging;

/// <summary>
///     The names a host gives to OpenTelemetry to export what the messaging records.
/// </summary>
public static class MessagingTelemetryConstants
{
    /// <summary>The source of the traces of the handling of a message.</summary>
    public const string ActivitySourceName = "MGremy.Platform.Messaging";
}

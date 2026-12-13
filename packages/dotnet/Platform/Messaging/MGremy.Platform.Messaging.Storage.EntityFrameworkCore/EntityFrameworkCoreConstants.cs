namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore;

internal static class EntityFrameworkCoreConstants
{
    /// <summary>The default prefix of the tables, keeping them apart from those of the application.</summary>
    public const string TablePrefix = "messaging_";

    /// <summary>The name of the outbox table, after the prefix.</summary>
    public const string OutboxTable = "outbox";

    /// <summary>The name of the inbox table, after the prefix.</summary>
    public const string InboxTable = "inbox";

    /// <summary>The longest module identifier, message name, queue name or actor the tables accept.</summary>
    public const int NameMaxLength = 200;

    /// <summary>The length of a W3C <c>traceparent</c>: <c>00-{32 hex}-{16 hex}-{2 hex}</c>.</summary>
    public const int TraceParentMaxLength = 55;
}

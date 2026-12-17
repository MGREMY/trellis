namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore;

/// <summary>
///     Where the tables of the messaging go. Choose it once, before the first migration: a change is a new migration
///     that moves the tables.
/// </summary>
public sealed class MessagingTablesOption
{
    /// <summary>Gets or sets the schema of the tables, or <c>null</c> for the default schema of the DbContext.</summary>
    public string? Schema { get; set; }

    /// <summary>Gets or sets the prefix of the table names: <c>messaging_</c> gives <c>messaging_outbox</c>.</summary>
    public string TablePrefix { get; set; } = EntityFrameworkCoreConstants.TablePrefix;
}

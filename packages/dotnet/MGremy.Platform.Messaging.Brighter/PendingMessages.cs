using Microsoft.EntityFrameworkCore.Storage;
using Paramore.Brighter;

namespace MGremy.Platform.Messaging.Brighter;

/// <summary>The messages published in a unit of work and not saved yet, and how the current save deposits them.</summary>
internal sealed class PendingMessages
{
    public List<Message> Messages { get; } = [];

    /// <summary>How many of the messages the current save has written to the outbox.</summary>
    public int Deposited { get; set; }

    /// <summary>The transaction opened for the current save, when the application had none.</summary>
    public IDbContextTransaction? OwnTransaction { get; set; }

    /// <summary>The transaction of the application, with a savepoint before the deposit.</summary>
    public IDbContextTransaction? CallerTransaction { get; set; }

    /// <summary>The commit of the transaction we opened failed, after EF Core had marked the entities as saved.</summary>
    public bool CommitFailed { get; set; }
}

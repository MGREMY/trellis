using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Stores;

internal sealed class InboxStore<TDbContext> : IInboxStore
    where TDbContext : DbContext
{
    private readonly TDbContext _db;

    public InboxStore(TDbContext db)
    {
        _db = db;
    }

    public async Task ExecuteAsync(Func<CancellationToken, Task> operation, CancellationToken ct)
    {
        // Inside the execution strategy of the DbContext: with EnableRetryOnFailure, EF Core refuses a transaction it
        // cannot run again as a whole, and runs this block again when the database fails for a moment
        var strategy = _db.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(
            async token =>
            {
                // What a failed run left in the DbContext must not be saved by the next one
                _db.ChangeTracker.Clear();

                await using var transaction = await _db.Database.BeginTransactionAsync(token);
                await operation(token);
                await _db.SaveChangesAsync(token);
                await transaction.CommitAsync(token);
            },
            ct);
    }

    public async Task<bool> TryAddAsync(Guid messageId, string queue, CancellationToken ct)
    {
        var inbox = _db.Set<InboxMessage>();

        if (await inbox.AnyAsync(x => x.MessageId == messageId && x.Queue == queue, ct))
            return false;

        // Saved with the handling: a Worker committing the same message at the same time fails on the key
        inbox.Add(new InboxMessage { MessageId = messageId, Queue = queue, HandledAt = DateTimeOffset.UtcNow });

        return true;
    }

    public async Task CleanAsync(DateTimeOffset handledBefore, CancellationToken ct)
    {
        await _db.Set<InboxMessage>().Where(x => x.HandledAt < handledBefore).ExecuteDeleteAsync(ct);
    }
}

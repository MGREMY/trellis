using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using Paramore.Brighter;
using Paramore.Brighter.PostgreSql.EntityFrameworkCore;

namespace MGremy.Platform.Messaging.Brighter;

/// <summary>
///     Writes the messages of a unit of work to the outbox of Brighter when the DbContext saves, in the transaction of the
///     data: the one of the application, or one opened for this save.
/// </summary>
internal sealed class DepositInterceptor<TDbContext> : SaveChangesInterceptor
    where TDbContext : DbContext
{
    private const string Savepoint = "messaging_deposit";

    // Brighter writes a batch in one command, and PostgreSQL accepts 65535 parameters
    private const int BatchSize = 1000;

    // By context and not by scope: a pooled DbContext builds its options, and gets this interceptor, outside any scope
    private readonly ConditionalWeakTable<DbContext, PendingMessages> _pending = [];
    private MessagingOutbox? _outbox;

    public PendingMessages Attach(TDbContext db)
    {
        var pending = _pending.GetOrCreateValue(db);
        // EF Core tells its interceptors about a failure but not about a concurrency conflict, and raises this event for
        // both. A cancellation is the opposite: see SaveChangesCanceledAsync.
        db.SaveChangesFailed += (_, _) => Abandon(pending);

        return pending;
    }

    /// <summary>Forgets what was never saved: the next user of a pooled DbContext must not send it.</summary>
    public void Detach(TDbContext db)
    {
        _pending.Remove(db);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        return Find(eventData.Context) is { Messages.Count: > 0 }
            ? throw new InvalidOperationException("Messages were published in this unit of work: save it with SaveChangesAsync, not SaveChanges.")
            : result;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (Find(eventData.Context) is not { } pending) return result;

        if (pending.CommitFailed)
            throw new InvalidOperationException(
                "The commit of a previous SaveChangesAsync failed, after EF Core had marked the entities as saved: " +
                "this DbContext no longer matches the database, start again in a new scope.");

        // Still there when an interceptor after this one threw: EF Core reports no failure in that case
        RollbackOwn(pending);

        if (pending.Messages.Count == 0) return result;

        var db = (TDbContext)eventData.Context!;
        try
        {
            if (db.Database.CurrentTransaction is { } transaction)
            {
                // The savepoint of EF Core comes after the deposit: a failed save caught by the application would leave
                // the messages in its transaction
                await transaction.CreateSavepointAsync(Savepoint, cancellationToken);
                pending.CallerTransaction = transaction;
            }
            else
            {
                pending.OwnTransaction = await db.Database.BeginTransactionAsync(cancellationToken);
            }

            await DepositAsync(db, pending, cancellationToken);
        }
        catch
        {
            Abandon(pending);
            throw;
        }

        return result;
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (Find(eventData.Context) is not { } pending || pending is { OwnTransaction: null, CallerTransaction: null })
            return result;

        // EF Core has accepted the changes: from here, a failure of our transaction cannot be retried on this context
        pending.CommitFailed = pending.OwnTransaction is not null;

        // Those published while saving, by an interceptor after this one
        await DepositAsync((TDbContext)eventData.Context!, pending, cancellationToken);

        if (pending.OwnTransaction is { } own)
        {
            await own.CommitAsync(cancellationToken);
            pending.OwnTransaction = null;
            pending.CommitFailed = false;
            await own.DisposeAsync();
        }
        else
        {
            await pending.CallerTransaction!.ReleaseSavepointAsync(Savepoint, cancellationToken);
            pending.CallerTransaction = null;
        }

        pending.Messages.Clear();
        pending.Deposited = 0;

        return result;
    }

    public override Task SaveChangesCanceledAsync(DbContextEventData eventData, CancellationToken cancellationToken = default)
    {
        if (Find(eventData.Context) is { } pending) Abandon(pending);

        return Task.CompletedTask;
    }

    private PendingMessages? Find(DbContext? db)
    {
        return db is not null && _pending.TryGetValue(db, out var pending) ? pending : null;
    }

    private async Task DepositAsync(TDbContext db, PendingMessages pending, CancellationToken ct)
    {
        _outbox ??= new MessagingOutbox((NpgsqlConnection)db.Database.GetDbConnection());
        var transaction = new PostgreSqlEntityFrameworkTransactionProvider<TDbContext>(db);

        foreach (var batch in pending.Messages.Skip(pending.Deposited).Chunk(BatchSize))
        {
            await _outbox.AddAsync(batch, new RequestContext(), transactionProvider: transaction, cancellationToken: ct);
            pending.Deposited += batch.Length;
        }
    }

    // The messages stay, for the next save
    private static void Abandon(PendingMessages pending)
    {
        RollbackOwn(pending);

        if (pending.CallerTransaction is not { } caller) return;

        pending.CallerTransaction = null;
        pending.Deposited = 0;
        try
        {
            caller.RollbackToSavepoint(Savepoint);
        }
        catch (Exception)
        {
            // The connection is lost, and its transaction with it: the failure of the save is the one to report
        }
    }

    private static void RollbackOwn(PendingMessages pending)
    {
        if (pending.OwnTransaction is not { } own) return;

        pending.OwnTransaction = null;
        pending.Deposited = 0;
        try
        {
            // Disposing rolls back, and leaves no transaction on the context even when the connection is lost
            own.Dispose();
        }
        catch (Exception)
        {
            // The failure of the save is the one to report
        }
    }
}

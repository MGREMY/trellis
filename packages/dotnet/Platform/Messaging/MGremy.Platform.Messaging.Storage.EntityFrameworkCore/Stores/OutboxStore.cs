using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Stores;

internal sealed class OutboxStore<TDbContext> : IOutboxStore
    where TDbContext : DbContext
{
    private readonly TDbContext _db;
    private readonly IServiceScopeFactory _scopes;
    private readonly TimeProvider _timeProvider;
    private readonly OutboxCleanup _cleanup;

    public OutboxStore(
        TDbContext db,
        IServiceScopeFactory scopes,
        TimeProvider timeProvider,
        IOptions<EntityFrameworkCoreStorageOption> option)
    {
        _db = db;
        _scopes = scopes;
        _timeProvider = timeProvider;
        _cleanup = option.Value.OutboxCleanup;
    }

    public void Add(OutgoingMessage message)
    {
        _db.Set<OutboxMessage>().Add(ToEntity(message));
    }

    public async Task AddNowAsync(OutgoingMessage message, CancellationToken ct)
    {
        // A DbContext of its own: saving the one of the caller would also save the changes it has not saved yet
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDbContext>();

        db.Set<OutboxMessage>().Add(ToEntity(message));
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<OutgoingMessage>> ClaimAsync(
        int batchSize,
        DateTimeOffset claimedUntil,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow();
        var claim = Guid.NewGuid();
        var messages = _db.Set<OutboxMessage>();

        // Three statements any database runs the same way. The update checks again that each message is still free: when
        // two Workers pick the same candidates, the database runs their updates one after the other, and the second one
        // finds them taken. Only the messages carrying this claim are then read.
        var candidates = await messages
            .Where(x => x.SentAt == null && (x.ClaimedUntil == null || x.ClaimedUntil < now))
            .OrderBy(x => x.CreatedAt)
            .Take(batchSize)
            .Select(x => x.Id)
            .ToListAsync(ct);

        if (candidates is []) return [];

        await messages
            .Where(x => candidates.Contains(x.Id)
                        && x.SentAt == null
                        && (x.ClaimedUntil == null || x.ClaimedUntil < now))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.ClaimedBy, claim)
                    .SetProperty(x => x.ClaimedUntil, claimedUntil),
                ct);

        return await messages
            .AsNoTracking()
            .Where(x => x.ClaimedBy == claim)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new OutgoingMessage(x.Id, x.ModuleId, x.Name, x.Body, x.InitiatedBy, x.TraceParent, x.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task CompleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        var sent = _db.Set<OutboxMessage>().Where(x => ids.Contains(x.Id));

        switch (_cleanup)
        {
            case OutboxCleanup.Delete:
                await sent.ExecuteDeleteAsync(ct);
                break;
            case OutboxCleanup.Keep:
                var now = _timeProvider.GetUtcNow();
                await sent.ExecuteUpdateAsync(setters => setters.SetProperty(x => x.SentAt, now), ct);
                break;
        }
    }

    private static OutboxMessage ToEntity(OutgoingMessage message)
    {
        return new OutboxMessage
        {
            Id = message.Id,
            ModuleId = message.ModuleId,
            Name = message.Name,
            Body = message.Body,
            InitiatedBy = message.InitiatedBy,
            TraceParent = message.TraceParent,
            CreatedAt = message.CreatedAt,
        };
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Messaging.Brighter;

/// <summary>Refuses to start when the outbox cannot work: a retrying execution strategy, or missing tables.</summary>
internal sealed class MessagingStartupCheck<TDbContext> : IHostedService
    where TDbContext : DbContext
{
    private readonly IServiceScopeFactory _scopes;

    public MessagingStartupCheck(IServiceScopeFactory scopes)
    {
        _scopes = scopes;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDbContext>().Database;

        if (db.CreateExecutionStrategy().RetriesOnFailure)
            throw new PlatformStartupException(
            [
                $"{typeof(TDbContext).Name} uses a retrying execution strategy: remove EnableRetryOnFailure. The messages are " +
                "saved with the data in a transaction opened by SaveChangesAsync, which EF Core refuses under such a strategy.",
            ]);

        var existing = await db
            .SqlQuery<string>($"SELECT table_name::text AS \"Value\" FROM information_schema.tables WHERE table_schema = {MessagingSetup.Schema}")
            .ToListAsync(cancellationToken);

        if (MessagingSetup.Tables.Except(existing).ToArray() is { Length: > 0 } missing)
            throw new PlatformStartupException(
            [
                $"The messaging tables are missing from the '{MessagingSetup.Schema}' schema ({string.Join(", ", missing)}): " +
                "run the messaging-postgresql.sql script of MGremy.Platform.Messaging.Brighter in a migration of the application.",
            ]);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

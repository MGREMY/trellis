using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Extensions;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;
using MGremy.Tests.Shared.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Tests.TestInfrastructure;

/// <summary>
/// The services of an application storing its messages with EF Core in the database of the test, on a clock the test
/// moves. The stores are internal: the tests resolve them, a scope being one request or one batch.
/// </summary>
public sealed class StorageServices : IAsyncDisposable
{
    private readonly ServiceProvider _provider;
    private readonly Type _dbContext;

    public ManualTimeProvider Time { get; } = new();

    private StorageServices(ServiceProvider provider, Type dbContext)
    {
        _provider = provider;
        _dbContext = dbContext;
    }

    public static Task<StorageServices> CreateAsync(
        TestDatabase database,
        Action<EntityFrameworkCoreStorageOption>? storage = null,
        bool retryOnFailure = false)
    {
        return CreateAsync<AppDbContext>(database, storage, retryOnFailure);
    }

    public static async Task<StorageServices> CreateAsync<TDbContext>(
        TestDatabase database,
        Action<EntityFrameworkCoreStorageOption>? storage = null,
        bool retryOnFailure = false)
        where TDbContext : DbContext
    {
        var services = new ServiceCollection();
        services.AddDbContext<TDbContext>(o => o.UseNpgsql(
            database.ConnectionString,
            npgsql =>
            {
                if (retryOnFailure)
                    npgsql.EnableRetryOnFailure();
            }));

        StorageServices? result = null;
        services.AddSingleton<TimeProvider>(_ => result!.Time);
        services.AddMessaging(m => m.UseEntityFrameworkCore<TDbContext>(storage));

        result = new StorageServices(services.BuildServiceProvider(), typeof(TDbContext));

        await using var scope = result.Scope();
        await DatabaseSchema.CreateAsync(scope.ServiceProvider.GetRequiredService<TDbContext>());

        return result;
    }

    /// <summary>The DbContext the messages are stored with, in this scope.</summary>
    public DbContext Db(AsyncServiceScope scope)
    {
        return (DbContext)scope.ServiceProvider.GetRequiredService(_dbContext);
    }

    public AsyncServiceScope Scope()
    {
        return _provider.CreateAsyncScope();
    }

    public OutgoingMessage Message(string title = "Hello")
    {
        return new OutgoingMessage(
            Guid.CreateVersion7(),
            "alpha",
            "alpha.alpha-message",
            $$"""{"title":"{{title}}"}""",
            "anonymous",
            null,
            Time.GetUtcNow());
    }

    public ValueTask DisposeAsync()
    {
        return _provider.DisposeAsync();
    }
}

/// <summary>A clock the test moves; it starts at the time of the system.</summary>
public sealed class ManualTimeProvider : TimeProvider
{
    // To the millisecond: PostgreSQL keeps microseconds, a time read back must equal the one written
    private DateTimeOffset _now = DateTimeOffset.UnixEpoch.AddMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan duration)
    {
        _now += duration;
    }
}

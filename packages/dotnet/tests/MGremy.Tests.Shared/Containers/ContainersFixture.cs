using MGremy.Tests.Shared.Database;
using Testcontainers.PostgreSql;

namespace MGremy.Tests.Shared.Containers;

/// <summary>
/// Starts PostgreSQL once for a whole test assembly. Only the projects declaring
/// <c>[assembly: AssemblyFixture(typeof(ContainersFixture))]</c> use it; tests receive it through their constructor.
/// </summary>
/// <remarks>
/// xUnit creates and initializes assembly fixtures even when a filter only selects unit tests, so the container is not
/// started by xUnit (the fixture deliberately does not implement <see cref="Xunit.IAsyncLifetime"/>) but lazily:
/// tests needing it call <see cref="EnsureStartedAsync"/> first (typically in <c>InitializeAsync</c>). A unit-only run
/// (<c>--filter-trait "Category=Unit"</c>) therefore never needs Docker.
/// </remarks>
public sealed class ContainersFixture : IAsyncDisposable
{
    /// <summary>Available once <see cref="EnsureStartedAsync"/> has completed.</summary>
    public string DatabaseConnectionString => Started(_postgres.GetConnectionString);

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18.3").Build();
    private readonly Lazy<Task> _start;
    private readonly SemaphoreSlim _resetLock = new(1, 1);
    private DatabaseReset? _databaseReset;

    public ContainersFixture()
    {
        _start = new Lazy<Task>(() => _postgres.StartAsync());
    }

    /// <summary>Starts the container on the first call; later calls wait for the same start.</summary>
    public Task EnsureStartedAsync()
    {
        return _start.Value;
    }

    /// <summary>
    /// Empties the default database (every table except the migration history), so each test starts from a clean
    /// state. Call it once the schema exists: the tables to empty are read on the first call and reused for the whole
    /// run (the schema of a test assembly does not change during the run).
    /// </summary>
    /// <param name="ct">Cancellation token of the reset, waiting for a reset in progress included.</param>
    public async Task ResetAsync(CancellationToken ct = default)
    {
        await _resetLock.WaitAsync(ct);
        try
        {
            _databaseReset ??= await DatabaseReset.CreateAsync(DatabaseConnectionString, ct);
            await _databaseReset.ResetAsync();
        }
        finally
        {
            _resetLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_databaseReset is not null)
            await _databaseReset.DisposeAsync();

        _resetLock.Dispose();
        await _postgres.DisposeAsync();
    }

    private string Started(Func<string> value)
    {
        if (!_start.IsValueCreated || !_start.Value.IsCompletedSuccessfully)
            throw new InvalidOperationException($"Call {nameof(EnsureStartedAsync)} before using the containers.");

        return value();
    }
}

using Testcontainers.Redis;

namespace MGremy.Tests.Shared.Containers;

/// <summary>
/// Starts Redis once for a whole test assembly. Only the projects declaring
/// <c>[assembly: AssemblyFixture(typeof(RedisFixture))]</c> use it, so a project that only needs PostgreSQL never starts it.
/// </summary>
/// <remarks>
/// Like <see cref="ContainersFixture"/>, the container is started lazily by <see cref="EnsureStartedAsync"/> and not by
/// xUnit, so a unit-only run (<c>--filter-trait "Category=Unit"</c>) needs no Docker.
/// </remarks>
public sealed class RedisFixture : IAsyncDisposable
{
    /// <summary>Available once <see cref="EnsureStartedAsync"/> has completed.</summary>
    public string ConnectionString => _start.IsValueCreated && _start.Value.IsCompletedSuccessfully
        ? _redis.GetConnectionString()
        : throw new InvalidOperationException($"Call {nameof(EnsureStartedAsync)} before using the containers.");

    private readonly RedisContainer _redis = new RedisBuilder("redis:8.6").Build();
    private readonly Lazy<Task> _start;

    public RedisFixture()
    {
        _start = new Lazy<Task>(() => _redis.StartAsync());
    }

    /// <summary>Starts the container on the first call; later calls wait for the same start.</summary>
    public Task EnsureStartedAsync()
    {
        return _start.Value;
    }

    /// <summary>Removes every key of every database, so each test starts from an empty Redis.</summary>
    public async Task FlushAsync(CancellationToken ct = default)
    {
        await EnsureStartedAsync();

        var result = await _redis.ExecAsync(["redis-cli", "FLUSHALL"], ct);

        if (result.ExitCode != 0)
            throw new InvalidOperationException($"FLUSHALL failed: {result.Stderr}");
    }

    public ValueTask DisposeAsync()
    {
        return _redis.DisposeAsync();
    }
}

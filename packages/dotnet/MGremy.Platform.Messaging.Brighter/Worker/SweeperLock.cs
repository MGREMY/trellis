using System.Collections.Concurrent;
using Npgsql;
using Paramore.Brighter;

namespace MGremy.Platform.Messaging.Brighter.Worker;

/// <summary>
///     Lets one Worker at a time empty the outbox, with a PostgreSQL advisory lock that a lost connection releases.
/// </summary>
/// <remarks>
///     The lock of Brighter 10.8.2 derives its key from <c>string.GetHashCode()</c>, which is random in each process: two
///     Workers never exclude each other.
/// </remarks>
internal sealed class SweeperLock : IDistributedLock
{
    private readonly string _connectionString;
    private readonly ConcurrentDictionary<string, NpgsqlConnection> _held = new();

    public SweeperLock(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<string?> ObtainLockAsync(string resource, CancellationToken cancellationToken)
    {
        var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT pg_try_advisory_lock(hashtextextended($1, 0))", connection)
            {
                Parameters = { new NpgsqlParameter { Value = $"{MessagingSetup.Schema}.{resource}" } },
            };

            if (await command.ExecuteScalarAsync(cancellationToken) is true && _held.TryAdd(resource, connection))
                return resource;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }

        await connection.DisposeAsync();

        return null;
    }

    public async Task ReleaseLockAsync(string resource, string lockId, CancellationToken cancellationToken)
    {
        if (!_held.TryRemove(resource, out var connection)) return;

        await using (connection)
        {
            // The connection goes back to its pool: closing it is not enough to release the lock at once
            await using var command = new NpgsqlCommand("SELECT pg_advisory_unlock_all()", connection);
            await command.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }
}

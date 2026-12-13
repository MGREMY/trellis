using MGremy.Tests.Shared.Containers;
using Npgsql;

namespace MGremy.Platform.EntityFrameworkCore.Tests.TestInfrastructure;

/// <summary>
/// A database of its own on the shared container. The tests here create their schema from different models, which would
/// clash in one database.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly string _administration;
    private readonly string _name;

    public string ConnectionString { get; }

    private TestDatabase(string administration, string name)
    {
        _administration = administration;
        _name = name;
        ConnectionString = new NpgsqlConnectionStringBuilder(administration) { Database = name }.ToString();
    }

    public static async Task<TestDatabase> CreateAsync(ContainersFixture containers, CancellationToken ct)
    {
        await containers.EnsureStartedAsync();

        var database = new TestDatabase(containers.DatabaseConnectionString, $"test_{Guid.NewGuid():N}");
        await database.ExecuteAsync($"CREATE DATABASE \"{database._name}\"", ct);

        return database;
    }

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await ExecuteAsync($"DROP DATABASE IF EXISTS \"{_name}\" WITH (FORCE)", CancellationToken.None);
    }

    /// <summary>Runs a query and returns the first column of each row.</summary>
    public async Task<List<string>> QueryAsync(string sql, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(ct);

        var rows = new List<string>();
        while (await reader.ReadAsync(ct))
            rows.Add(reader.GetString(0));

        return rows;
    }

    private async Task ExecuteAsync(string sql, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(_administration);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(ct);
    }
}

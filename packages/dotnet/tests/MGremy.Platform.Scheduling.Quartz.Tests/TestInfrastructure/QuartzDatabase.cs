using MGremy.Tests.Shared.Database;
using Npgsql;

namespace MGremy.Platform.Scheduling.Quartz.Tests.TestInfrastructure;

/// <summary>Runs the script of the package and reads or edits the Quartz tables, as the tests need.</summary>
public static class QuartzDatabase
{
    public const string SchedulerName = "mgremy-platform";

    public static async Task CreateTablesAsync(TestDatabase database, CancellationToken ct)
    {
        await ExecuteAsync(database, await File.ReadAllTextAsync("quartz-postgresql.sql", ct), ct);
    }

    public static async Task ExecuteAsync(TestDatabase database, string sql, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(ct);
    }

    public static async Task<List<string>> JobsAsync(TestDatabase database, CancellationToken ct)
    {
        return await database.QueryAsync("SELECT job_name FROM quartz.qrtz_job_details ORDER BY job_name", ct);
    }

    public static async Task<string> ScalarAsync(TestDatabase database, string sql, CancellationToken ct)
    {
        return (await database.QueryAsync($"SELECT ({sql})::text", ct)).Single();
    }

    /// <summary>Moves the next fire time of a job, in milliseconds from now.</summary>
    public static async Task SetNextFireAsync(TestDatabase database, string jobName, long millisecondsFromNow, CancellationToken ct)
    {
        var at = DateTimeOffset.UtcNow.AddMilliseconds(millisecondsFromNow).UtcDateTime.Ticks;
        await ExecuteAsync(
            database,
            $"UPDATE quartz.qrtz_triggers SET next_fire_time = {at} WHERE trigger_name = '{jobName}'",
            ct);
    }
}

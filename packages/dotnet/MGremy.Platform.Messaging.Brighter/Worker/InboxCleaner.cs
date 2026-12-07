using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace MGremy.Platform.Messaging.Brighter.Worker;

/// <summary>
///     Forgets the messages handled long ago, at startup then every hour: a duplicate comes back within seconds, or when a
///     broker that was down is up again.
/// </summary>
/// <remarks>The Workers need no lock: deleting the same rows twice is harmless.</remarks>
internal sealed class InboxCleaner : BackgroundService
{
    private static readonly TimeSpan Retention = TimeSpan.FromDays(30);
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly string _connectionString;
    private readonly ILogger<InboxCleaner> _logger;

    public InboxCleaner(string connectionString, ILogger<InboxCleaner> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
                await CleanAsync(stoppingToken);
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The Worker is stopping
        }
    }

    private async Task CleanAsync(CancellationToken ct)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);
            await using var command = new NpgsqlCommand("DELETE FROM messaging.inbox WHERE handled_at < now() - $1", connection)
            {
                Parameters = { new NpgsqlParameter<TimeSpan> { TypedValue = Retention } },
            };
            await command.ExecuteNonQueryAsync(ct);
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            // An exception leaving a background service stops the host, and the next run deletes the same rows
            _logger.LogWarning(exception, "The inbox could not be cleaned: it will be tried again in {Interval}", Interval);
        }
    }
}

using MGremy.Platform.Messaging.Abstractions.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Messaging.Receiving;

/// <summary>
///     Forgets the messages handled longer ago than <see cref="MessagingOption.InboxRetention" />, every hour. Several
///     Workers cleaning at the same time delete the same rows: no harm.
/// </summary>
internal sealed class InboxCleaner : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<InboxCleaner> _logger;
    private readonly MessagingOption _option;

    public InboxCleaner(
        IServiceScopeFactory scopes,
        TimeProvider timeProvider,
        ILogger<InboxCleaner> logger,
        IOptions<MessagingOption> option)
    {
        _scopes = scopes;
        _timeProvider = timeProvider;
        _logger = logger;
        _option = option.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(MessagingConstants.InboxCleanInterval, _timeProvider);

        do
        {
            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                var inbox = scope.ServiceProvider.GetRequiredService<IInboxStore>();

                await inbox.CleanAsync(_timeProvider.GetUtcNow() - _option.InboxRetention, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                // The database is down: the next cleaning will delete these rows too
                _logger.LogError(e, "The inbox could not be cleaned: trying again at the next cleaning");
            }
        } while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try
        {
            return await timer.WaitForNextTickAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return false;
        }
    }
}

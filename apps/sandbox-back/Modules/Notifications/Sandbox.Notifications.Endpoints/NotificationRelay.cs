using MGremy.Platform.Abstractions.Realtime;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sandbox.Notifications.Abstractions;
using System.Text.Json;

namespace Sandbox.Notifications.Endpoints;

/// <summary>
///     Gives the notifications signaled by the Worker to the browsers connected to this API. Every API receives every
///     signal, so the hub needs no backplane.
/// </summary>
internal sealed class NotificationRelay : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private readonly IRealtimeSignal _signal;
    private readonly IHubContext<NotificationHub> _hub;
    private readonly ILogger<NotificationRelay> _logger;

    public NotificationRelay(IRealtimeSignal signal, IHubContext<NotificationHub> hub, ILogger<NotificationRelay> logger)
    {
        _signal = signal;
        _hub = hub;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
            try
            {
                await using var subscription = await _signal.SubscribeAsync(NotificationSignal.Channel, RelayAsync, stoppingToken);
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning(exception, "The notifications are not pushed: trying again in {Delay}", RetryDelay);
                await Task.Delay(RetryDelay, stoppingToken);
            }
    }

    private async Task RelayAsync(string payload)
    {
        var signal = JsonSerializer.Deserialize<NotificationSignal>(payload, JsonSerializerOptions.Web)!;

        await _hub.Clients
            .Groups(signal.UserIds.Select(NotificationHub.UserGroup))
            .SendAsync(NotificationHub.Notification, NotificationApiResponse.From(signal.Envelope, isRead: false));
    }
}

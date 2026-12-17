using System.Text.Json;
using MGremy.Platform.Realtime.Abstractions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MyApp.Modules.Notifications.Abstractions.Signals;
using MyApp.Modules.Notifications.Endpoints.Responses;

namespace MyApp.Modules.Notifications.Endpoints.Hubs;

/// <summary>
///     Gives the notifications signaled by the Worker to the browsers connected to this API. Every API receives every
///     signal, so SignalR needs no backplane.
/// </summary>
internal sealed partial class NotificationRelay : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<NotificationRelay> _logger;
    private readonly IRealtimeSignal _realtimeSignal;

    public NotificationRelay(
        IRealtimeSignal realtimeSignal,
        IHubContext<NotificationHub> hubContext,
        ILogger<NotificationRelay> logger)
    {
        _realtimeSignal = realtimeSignal;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var subscription =
                    await _realtimeSignal.SubscribeAsync(NotificationSignal.Channel, PushAsync, ct);

                await Task.Delay(Timeout.Infinite, ct);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                // Redis is not reachable yet. Once subscribed, its client connects again by itself
                LogSubscriptionFailed(e);
                await Task.Delay(RetryDelay, ct);
            }
        }
    }

    private async Task PushAsync(string payload)
    {
        var signal = JsonSerializer.Deserialize<NotificationSignal>(payload, JsonSerializerOptions.Web)!;

        await _hubContext.Clients
            .Groups(signal.UserIds.Select(NotificationHub.UserGroup))
            .SendAsync(NotificationHub.NotificationMethod, new NotificationApiResponse(signal.Notification));
    }
}

using MGremy.Platform.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using MyApp.Modules.Notifications.Endpoints.Responses;

namespace MyApp.Modules.Notifications.Endpoints.Hubs;

/// <summary>
///     Pushes the notifications of the connected user. The browser sends nothing.
/// </summary>
internal sealed class NotificationHub : Hub
{
    /// <summary>The method of the browser receiving a <see cref="NotificationApiResponse" />.</summary>
    public const string NotificationMethod = "notification";

    private readonly ICurrentUser _currentUser;

    public NotificationHub(ICurrentUser currentUser)
    {
        _currentUser = currentUser;
    }

    /// <summary>The group of the connections of a user: one for each open tab.</summary>
    public static string UserGroup(Guid userId) => $"users:{userId}";

    public override async Task OnConnectedAsync()
    {
        if (await _currentUser.GetIdAsync(Context.ConnectionAborted) is not { } userId)
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId), Context.ConnectionAborted);
    }
}

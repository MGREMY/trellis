using MGremy.Platform.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Sandbox.Notifications.Endpoints;

/// <summary>Pushes the notifications of the connected user. The browser sends nothing.</summary>
internal sealed class NotificationHub : Hub
{
    /// <summary>The message holding a <see cref="NotificationApiResponse" />.</summary>
    public const string Notification = "notification";

    private readonly ICurrentUser _user;

    public NotificationHub(ICurrentUser user)
    {
        _user = user;
    }

    public static string UserGroup(Guid userId)
    {
        return $"users:{userId}";
    }

    public override async Task OnConnectedAsync()
    {
        if (await _user.GetIdAsync(Context.ConnectionAborted) is { } userId)
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId), Context.ConnectionAborted);
        else
            Context.Abort();
    }
}

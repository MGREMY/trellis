using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Notifications.Abstractions;

/// <summary>The latest notifications of the current user, without those of the inactive modules.</summary>
public interface INotificationList : IServiceAsync<INotificationList.Request, NotificationServiceResponse[]>
{
    public sealed record Request(int Limit);
}

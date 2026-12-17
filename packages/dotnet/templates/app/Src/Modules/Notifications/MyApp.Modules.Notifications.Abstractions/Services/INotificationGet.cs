using MGremy.Platform.Abstractions.Services;
using MyApp.Modules.Notifications.Abstractions.Responses;

namespace MyApp.Modules.Notifications.Abstractions.Services;

/// <summary>Gives the latest notifications of the current user, without the ones of the inactive modules.</summary>
public interface INotificationGet : IServiceAsync<INotificationGet.Request, NotificationServiceResponse[]>
{
    public sealed record Request(int Take);
}

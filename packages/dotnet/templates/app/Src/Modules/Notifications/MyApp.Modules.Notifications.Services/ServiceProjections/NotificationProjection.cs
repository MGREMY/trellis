using System.Linq.Expressions;
using MyApp.Domain.Models.Models;
using MyApp.Modules.Notifications.Abstractions.Responses;

namespace MyApp.Modules.Notifications.Services.ServiceProjections;

internal static class NotificationProjection
{
    internal static readonly Expression<Func<Notification, NotificationServiceResponse>> ToNotificationServiceResponse =
        notification => new NotificationServiceResponse
        {
            Id = notification.Id,
            Module = notification.Module,
            Type = notification.Type,
            Payload = notification.Payload,
            CreatedAt = notification.CreatedAt,
            // The other ones are never stored
            Persistent = true,
            IsRead = notification.ReadAt != null
        };
}

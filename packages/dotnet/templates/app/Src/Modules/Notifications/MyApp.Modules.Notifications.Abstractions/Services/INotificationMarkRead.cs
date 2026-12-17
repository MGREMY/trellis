using MGremy.Platform.Abstractions.Services;

namespace MyApp.Modules.Notifications.Abstractions.Services;

/// <summary>Marks a notification of the current user as read.</summary>
public interface INotificationMarkRead : IServiceAsync<Guid>;

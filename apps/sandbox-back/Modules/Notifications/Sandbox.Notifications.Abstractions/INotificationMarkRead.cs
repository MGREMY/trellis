using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Notifications.Abstractions;

/// <summary>Marks a notification of the current user as read.</summary>
public interface INotificationMarkRead : IServiceAsync<Guid>;

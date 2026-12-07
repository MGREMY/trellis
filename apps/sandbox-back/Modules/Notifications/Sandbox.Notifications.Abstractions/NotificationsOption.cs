namespace Sandbox.Notifications.Abstractions;

/// <summary>The configuration of the module, <c>Modules:Notifications</c>.</summary>
public sealed class NotificationsOption
{
    /// <summary>How long a notification is kept once read.</summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromDays(90);
}

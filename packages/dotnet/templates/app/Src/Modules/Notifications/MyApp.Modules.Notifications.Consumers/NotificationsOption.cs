namespace MyApp.Modules.Notifications.Consumers;

/// <summary>
///     Configuration schema of the module, bound from its section: <c>Modules:Notifications</c>.
/// </summary>
public sealed class NotificationsOption
{
    /// <summary>How long a notification is kept once read.</summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromDays(90);
}

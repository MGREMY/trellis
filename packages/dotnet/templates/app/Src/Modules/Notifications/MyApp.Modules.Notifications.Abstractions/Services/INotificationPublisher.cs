namespace MyApp.Modules.Notifications.Abstractions.Services;

/// <summary>
///     Notifies users. The notification is sent with the changes of the caller, by its next <c>SaveChangesAsync</c>, and
///     never if that save fails.
/// </summary>
public interface INotificationPublisher
{
    /// <summary>Notifies one user.</summary>
    /// <param name="userId">Id of the user in the application.</param>
    /// <param name="module">Id of the module publishing the notification.</param>
    /// <param name="type">Kind of notification inside the module, in kebab-case.</param>
    /// <param name="payload">The data the front needs to show the notification, never a text.</param>
    /// <param name="persistent"><c>false</c> for a technical event: pushed once, never stored.</param>
    /// <param name="ct">The cancellation token.</param>
    Task PublishToUserAsync(
        Guid userId,
        string module,
        string type,
        object payload,
        bool persistent = true,
        CancellationToken ct = default);

    /// <summary>Notifies several users.</summary>
    /// <param name="userIds">Ids of the users in the application.</param>
    /// <param name="module">Id of the module publishing the notification.</param>
    /// <param name="type">Kind of notification inside the module, in kebab-case.</param>
    /// <param name="payload">The data the front needs to show the notification, never a text.</param>
    /// <param name="persistent"><c>false</c> for a technical event: pushed once, never stored.</param>
    /// <param name="ct">The cancellation token.</param>
    Task PublishToUsersAsync(
        IEnumerable<Guid> userIds,
        string module,
        string type,
        object payload,
        bool persistent = true,
        CancellationToken ct = default);
}

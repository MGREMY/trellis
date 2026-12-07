namespace Sandbox.Notifications.Abstractions;

/// <summary>
///     Notifies users, from an API or a Worker. The notification leaves with the next <c>SaveChangesAsync</c>: none is sent
///     for a change that is not saved.
/// </summary>
public interface INotificationPublisher
{
    /// <param name="userId">The user to notify.</param>
    /// <param name="module">The id of the module publishing it.</param>
    /// <param name="type">The kind of notification inside the module, in kebab-case.</param>
    /// <param name="payload">The data of the notification, never a text.</param>
    /// <param name="persistent">False for a technical event: pushed, not stored.</param>
    /// <param name="ct">The cancellation token.</param>
    Task PublishToUserAsync(
        Guid userId, string module, string type, object payload, bool persistent = true, CancellationToken ct = default);

    /// <inheritdoc cref="PublishToUserAsync" />
    Task PublishToUsersAsync(
        IReadOnlyCollection<Guid> userIds, string module, string type, object payload, bool persistent = true, CancellationToken ct = default);
}

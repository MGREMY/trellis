namespace MGremy.Platform.AspNetCore.Authorization;

/// <summary>
///     The user of the current HTTP request, implemented by the application and registered as a scoped service. The
///     permissions and the actor of the request rely on it: an API without it cannot answer any request.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Gets the identifier of the user in the application.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The identifier, or <c>null</c> when the caller is anonymous or unknown to the application.</returns>
    Task<Guid?> GetIdAsync(CancellationToken ct = default);

    /// <summary>Gets the effective permissions of the user, such as <c>blogs:write</c>.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The permission keys; <c>*</c> grants every permission.</returns>
    Task<IReadOnlySet<string>> GetPermissionsAsync(CancellationToken ct = default);
}

namespace MGremy.Platform.Abstractions.Startup;

/// <summary>
///     Checks that the application is consistent before it starts: what depends on several registrations, or on the
///     state of an outside resource such as the database. Every check runs once, before the hosted services start, and
///     the host refuses to start with the problems of all the checks.
/// </summary>
/// <remarks>
///     A check is resolved from a scope, so it can inject scoped services such as a <c>DbContext</c>. It blocks the
///     start: an outside resource that may be briefly unavailable belongs in a health check, not here.
/// </remarks>
public interface IStartupCheck
{
    /// <summary>Runs the check.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>Every problem found, one sentence each saying how to fix it; empty when there is none.</returns>
    Task<IReadOnlyList<string>> CheckAsync(CancellationToken ct);
}

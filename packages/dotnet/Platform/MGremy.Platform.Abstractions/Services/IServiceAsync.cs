namespace MGremy.Platform.Abstractions.Services;

/// <summary>
///     A use case that takes a query and returns no value.
/// </summary>
/// <typeparam name="TQuery">The input of the use case.</typeparam>
public interface IServiceAsync<in TQuery>
{
    /// <summary>Runs the use case.</summary>
    /// <param name="query">The input of the use case.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A success, or the error that prevented it.</returns>
    Task<ServiceResponse> ExecuteAsync(TQuery query, CancellationToken ct = default);
}

/// <summary>
///     A use case that takes a query and returns a value.
/// </summary>
/// <typeparam name="TQuery">The input of the use case.</typeparam>
/// <typeparam name="TResult">The value returned on success.</typeparam>
public interface IServiceAsync<in TQuery, TResult>
{
    /// <summary>Runs the use case.</summary>
    /// <param name="query">The input of the use case.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The value, or the error that prevented it.</returns>
    Task<ServiceResponse<TResult>> ExecuteAsync(TQuery query, CancellationToken ct = default);
}

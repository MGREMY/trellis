namespace MGremy.Platform.Abstractions.Services;

/// <summary>
///     The success of a use case that returns no value.
/// </summary>
public sealed record ServiceSuccessResponse;

/// <summary>
///     The requested resource does not exist.
/// </summary>
/// <param name="Code">The stable, untranslated error code.</param>
/// <param name="Params">The values the code refers to, or <c>null</c> when there are none.</param>
public sealed record NotFoundError(string Code, IReadOnlyDictionary<string, object?>? Params = null);

/// <summary>
///     The request conflicts with the current state of a resource.
/// </summary>
/// <param name="Code">The stable, untranslated error code.</param>
/// <param name="Params">The values the code refers to, or <c>null</c> when there are none.</param>
public sealed record ConflictError(string Code, IReadOnlyDictionary<string, object?>? Params = null);

/// <summary>
///     The caller is not allowed to do this.
/// </summary>
/// <param name="Code">The stable, untranslated error code.</param>
/// <param name="Params">The values the code refers to, or <c>null</c> when there are none.</param>
public sealed record ForbiddenError(string Code, IReadOnlyDictionary<string, object?>? Params = null);

/// <summary>
///     The request is invalid.
/// </summary>
/// <param name="Code">The stable, untranslated error code.</param>
/// <param name="Params">The values the code refers to, or <c>null</c> when there are none.</param>
public sealed record InvalidError(string Code, IReadOnlyDictionary<string, object?>? Params = null);

/// <summary>
///     The error of a use case: a resource not found, a conflict, a forbidden action or an invalid request.
/// </summary>
public union ServiceErrorResponse(NotFoundError, ConflictError, ForbiddenError, InvalidError)
{
    /// <summary>Creates a not found error.</summary>
    /// <param name="code">The stable error code.</param>
    /// <param name="params">The values the code refers to.</param>
    /// <returns>The error.</returns>
    public static ServiceErrorResponse NotFound(string code, IReadOnlyDictionary<string, object?>? @params = null)
      => new NotFoundError(code, @params);

    /// <summary>Creates a conflict error.</summary>
    /// <param name="code">The stable error code.</param>
    /// <param name="params">The values the code refers to.</param>
    /// <returns>The error.</returns>
    public static ServiceErrorResponse Conflict(string code, IReadOnlyDictionary<string, object?>? @params = null)
      => new ConflictError(code, @params);

    /// <summary>Creates a forbidden error.</summary>
    /// <param name="code">The stable error code.</param>
    /// <param name="params">The values the code refers to.</param>
    /// <returns>The error.</returns>
    public static ServiceErrorResponse Forbidden(string code, IReadOnlyDictionary<string, object?>? @params = null)
      => new ForbiddenError(code, @params);

    /// <summary>Creates an invalid request error.</summary>
    /// <param name="code">The stable error code.</param>
    /// <param name="params">The values the code refers to.</param>
    /// <returns>The error.</returns>
    public static ServiceErrorResponse Invalid(string code, IReadOnlyDictionary<string, object?>? @params = null)
      => new InvalidError(code, @params);
}

/// <summary>
///     The outcome of a use case that returns no value: a success or an error.
/// </summary>
public union ServiceResponse(ServiceSuccessResponse, ServiceErrorResponse);

/// <summary>
///     The outcome of a use case that returns a value: the value or an error.
/// </summary>
/// <typeparam name="T">The value returned on success.</typeparam>
public union ServiceResponse<T>(T, ServiceErrorResponse);

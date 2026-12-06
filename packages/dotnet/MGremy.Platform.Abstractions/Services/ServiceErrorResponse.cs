namespace MGremy.Platform.Abstractions.Services;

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

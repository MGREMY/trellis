namespace MGremy.Platform.Abstractions.Services;

/// <summary>
///     The outcome of a use case that returns a value: the value or an error.
/// </summary>
/// <typeparam name="T">The value returned on success.</typeparam>
public union ServiceResponse<T>(T, ServiceErrorResponse);

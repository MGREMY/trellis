namespace MGremy.Platform.Abstractions.Services;

/// <summary>
///     The outcome of a use case that returns no value: a success or an error.
/// </summary>
public union ServiceResponse(ServiceSuccessResponse, ServiceErrorResponse);

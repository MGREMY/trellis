namespace MGremy.Pagination.Generator.Tests.TestModels;

/// <summary>
///     Thrown when a <see cref="PaginationServiceRequest" /> cannot be applied: unknown property or path, operator not supported
///     by the property type, unparsable value, path too deep...
/// </summary>
/// <remarks>
///     It always describes a client error (for example a <c>400 Bad Request</c> in an HTTP API); its
///     <see cref="Exception.Message" /> is meant to be understood by the client.
/// </remarks>
/// <param name="message">Description of what is invalid in the request.</param>
public sealed class InvalidPaginationRequestException(string message) : Exception(message);

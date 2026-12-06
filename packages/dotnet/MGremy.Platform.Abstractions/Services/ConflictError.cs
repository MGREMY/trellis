namespace MGremy.Platform.Abstractions.Services;

/// <summary>
///     The request conflicts with the current state of a resource.
/// </summary>
/// <param name="Code">The stable, untranslated error code.</param>
/// <param name="Params">The values the code refers to, or <c>null</c> when there are none.</param>
public sealed record ConflictError(string Code, IReadOnlyDictionary<string, object?>? Params = null);

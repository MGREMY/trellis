namespace MGremy.Platform.Abstractions.Services;

/// <summary>
///     The requested resource does not exist.
/// </summary>
/// <param name="Code">The stable, untranslated error code.</param>
/// <param name="Params">The values the code refers to, or <c>null</c> when there are none.</param>
public sealed record NotFoundError(string Code, IReadOnlyDictionary<string, object?>? Params = null);

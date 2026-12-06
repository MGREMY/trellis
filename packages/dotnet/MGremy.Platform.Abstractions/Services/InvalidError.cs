namespace MGremy.Platform.Abstractions.Services;

/// <summary>
///     The request is invalid.
/// </summary>
/// <param name="Code">The stable, untranslated error code.</param>
/// <param name="Params">The values the code refers to, or <c>null</c> when there are none.</param>
public sealed record InvalidError(string Code, IReadOnlyDictionary<string, object?>? Params = null);

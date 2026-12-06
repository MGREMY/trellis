namespace MGremy.Platform.Abstractions.Services;

/// <summary>
///     The caller is not allowed to do this.
/// </summary>
/// <param name="Code">The stable, untranslated error code.</param>
/// <param name="Params">The values the code refers to, or <c>null</c> when there are none.</param>
public sealed record ForbiddenError(string Code, IReadOnlyDictionary<string, object?>? Params = null);

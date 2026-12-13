namespace MGremy.Platform.AspNetCore.Validation;

/// <summary>One invalid value of a validation problem.</summary>
/// <param name="Pointer">JSON pointer (RFC 6901) to the value in the request body, empty for the whole body.</param>
/// <param name="Code">Stable code of the broken rule.</param>
/// <param name="Params">Values of the rule, such as its limits.</param>
internal sealed record ValidationError(string Pointer, string Code, IReadOnlyDictionary<string, object?>? Params);

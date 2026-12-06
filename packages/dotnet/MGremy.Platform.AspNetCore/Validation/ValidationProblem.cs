using System.Text.Json;
using FluentValidation.Results;
using MGremy.Platform.Abstractions.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MGremy.Platform.AspNetCore.Validation;

/// <summary>
///     Translates FluentValidation failures to a problem made of codes, without the messages.
/// </summary>
internal static class ValidationProblem
{
    // Built-in FluentValidation codes with the placeholders describing their rule. The others describe the submitted
    // value, or are a limit the rule does not have (the MinLength of a maximum length).
    private static readonly Dictionary<string, (string Code, string[] Params)> Validators = new()
    {
        ["NotEmptyValidator"] = (PlatformErrors.Required, []),
        ["NotNullValidator"] = (PlatformErrors.Required, []),
        ["EnumValidator"] = (PlatformErrors.InvalidValue, []),
        ["GreaterThanValidator"] = (PlatformErrors.GreaterThan, ["ComparisonValue"]),
        ["GreaterThanOrEqualValidator"] = (PlatformErrors.GreaterThanOrEqual, ["ComparisonValue"]),
        ["LessThanValidator"] = (PlatformErrors.LessThan, ["ComparisonValue"]),
        ["LessThanOrEqualValidator"] = (PlatformErrors.LessThanOrEqual, ["ComparisonValue"]),
        ["InclusiveBetweenValidator"] = (PlatformErrors.Between, ["From", "To"]),
        ["ExclusiveBetweenValidator"] = (PlatformErrors.BetweenExclusive, ["From", "To"]),
        ["MinimumLengthValidator"] = (PlatformErrors.MinLength, ["MinLength"]),
        ["MaximumLengthValidator"] = (PlatformErrors.MaxLength, ["MaxLength"]),
        ["LengthValidator"] = (PlatformErrors.Length, ["MinLength", "MaxLength"]),
        ["ExactLengthValidator"] = (PlatformErrors.Length, ["MinLength", "MaxLength"]),
        ["EmailValidator"] = (PlatformErrors.InvalidEmail, []),
        ["RegularExpressionValidator"] = (PlatformErrors.InvalidFormat, [])
    };

    // Placeholders describing the property itself, not the rule: PropertyValue would echo the submitted value
    private static readonly string[] HiddenPlaceholders =
        ["PropertyName", "PropertyValue", "PropertyPath", "CollectionIndex", "ComparisonProperty", "TotalLength"];

    public static ProblemHttpResult Create(IEnumerable<ValidationFailure> failures)
    {
        return TypedResults.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = PlatformErrors.ValidationFailed,
                ["errors"] = failures.Select(ToError).ToArray()
            });
    }

    private static ValidationError ToError(ValidationFailure failure)
    {
        var isBuiltIn = Validators.TryGetValue(failure.ErrorCode ?? string.Empty, out var validator);

        // Null on a failure built by hand (context.AddFailure in a Custom rule)
        var @params = failure.FormattedMessagePlaceholderValues?
            .Where(x => isBuiltIn ? validator.Params.Contains(x.Key) : !HiddenPlaceholders.Contains(x.Key))
            .ToDictionary(x => ToCamelCase(x.Key), object? (x) => x.Value);

        return new ValidationError(
            ToJsonPointer(failure.PropertyName),
            isBuiltIn ? validator.Code : ToCustomCode(failure.ErrorCode),
            @params is { Count: > 0 } ? @params : null);
    }

    // A failure without code (context.AddFailure) or of an unmapped built-in validator gets a generic code; a custom
    // code (WithErrorCode) is the one of the module
    private static string ToCustomCode(string? errorCode)
    {
        return string.IsNullOrEmpty(errorCode) || errorCode.EndsWith("Validator", StringComparison.Ordinal)
            ? PlatformErrors.Invalid
            : errorCode;
    }

    // Filters[0].Values[1].PropertyName -> /filters/0/values/1/propertyName
    private static string ToJsonPointer(string? propertyName)
    {
        if (string.IsNullOrWhiteSpace(propertyName)) return string.Empty;

        var segments = propertyName
            .Split('.')
            .SelectMany(x => x.Split('[', StringSplitOptions.RemoveEmptyEntries))
            .Select(x => x.TrimEnd(']'))
            .Select(x => ToCamelCase(x).Replace("~", "~0").Replace("/", "~1"));

        return "/" + string.Join('/', segments);
    }

    private static string ToCamelCase(string name)
    {
        return JsonNamingPolicy.CamelCase.ConvertName(name);
    }
}

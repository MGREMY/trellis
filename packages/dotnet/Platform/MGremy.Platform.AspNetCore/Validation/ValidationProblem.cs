using System.Text.Json;
using FluentValidation.Results;
using MGremy.Platform.Abstractions;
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
        ["NotEmptyValidator"] = (PlatformConstants.Errors.Required, []),
        ["NotNullValidator"] = (PlatformConstants.Errors.Required, []),
        ["EnumValidator"] = (PlatformConstants.Errors.InvalidValue, []),
        ["GreaterThanValidator"] = (PlatformConstants.Errors.GreaterThan, ["ComparisonValue"]),
        ["GreaterThanOrEqualValidator"] = (PlatformConstants.Errors.GreaterThanOrEqual, ["ComparisonValue"]),
        ["LessThanValidator"] = (PlatformConstants.Errors.LessThan, ["ComparisonValue"]),
        ["LessThanOrEqualValidator"] = (PlatformConstants.Errors.LessThanOrEqual, ["ComparisonValue"]),
        ["InclusiveBetweenValidator"] = (PlatformConstants.Errors.Between, ["From", "To"]),
        ["ExclusiveBetweenValidator"] = (PlatformConstants.Errors.BetweenExclusive, ["From", "To"]),
        ["MinimumLengthValidator"] = (PlatformConstants.Errors.MinLength, ["MinLength"]),
        ["MaximumLengthValidator"] = (PlatformConstants.Errors.MaxLength, ["MaxLength"]),
        ["LengthValidator"] = (PlatformConstants.Errors.Length, ["MinLength", "MaxLength"]),
        ["ExactLengthValidator"] = (PlatformConstants.Errors.Length, ["MinLength", "MaxLength"]),
        ["EmailValidator"] = (PlatformConstants.Errors.InvalidEmail, []),
        ["RegularExpressionValidator"] = (PlatformConstants.Errors.InvalidFormat, [])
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
                ["code"] = PlatformConstants.Errors.ValidationFailed,
                ["errors"] = failures.Select(ToError).ToArray()
            });
    }

    private static ValidationError ToError(ValidationFailure failure)
    {
        var isBuiltIn = Validators.TryGetValue(failure.ErrorCode ?? string.Empty, out var validator);

        // Null on a failure built by hand (context.AddFailure in a Custom rule)
        var @params = failure.FormattedMessagePlaceholderValues?
            .Where(x => isBuiltIn ? validator.Params.Contains(x.Key) : !HiddenPlaceholders.Contains(x.Key))
            .ToDictionary(x => JsonNamingPolicy.CamelCase.ConvertName(x.Key), object? (x) => x.Value);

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
            ? PlatformConstants.Errors.Invalid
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
            .Select(x => JsonNamingPolicy.CamelCase.ConvertName(x).Replace("~", "~0").Replace("/", "~1"));

        return "/" + string.Join('/', segments);
    }
}

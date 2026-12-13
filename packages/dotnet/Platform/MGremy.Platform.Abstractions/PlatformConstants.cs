namespace MGremy.Platform.Abstractions;

/// <summary>
///     The stable codes common to every module. They carry no module prefix and are never translated.
/// </summary>
public static class PlatformConstants
{
    /// <summary>
    ///     The stable error codes common to every module. They carry no module prefix and are never translated.
    /// </summary>
    public static class Errors
    {
        /// <summary>The request body failed validation; the details list each failing property.</summary>
        public const string ValidationFailed = "validation_failed";

        /// <summary>The resource was modified by someone else since it was read.</summary>
        public const string ConcurrencyConflict = "concurrency_conflict";

        /// <summary>A module or service that is part of the application cannot be reached.</summary>
        public const string ServiceUnavailable = "service_unavailable";

        /// <summary>The requested resource does not exist.</summary>
        public const string NotFound = "not_found";

        /// <summary>A validation failure without a more specific code.</summary>
        public const string Invalid = "invalid";

        /// <summary>A required value is missing or empty.</summary>
        public const string Required = "required";

        /// <summary>A value is not one of the accepted values.</summary>
        public const string InvalidValue = "invalid_value";

        /// <summary>A value must be greater than a limit.</summary>
        public const string GreaterThan = "greater_than";

        /// <summary>A value must be greater than or equal to a limit.</summary>
        public const string GreaterThanOrEqual = "greater_than_or_equal";

        /// <summary>A value must be less than a limit.</summary>
        public const string LessThan = "less_than";

        /// <summary>A value must be less than or equal to a limit.</summary>
        public const string LessThanOrEqual = "less_than_or_equal";

        /// <summary>A value must be within an inclusive range.</summary>
        public const string Between = "between";

        /// <summary>A value must be within an exclusive range.</summary>
        public const string BetweenExclusive = "between_exclusive";

        /// <summary>A text is shorter than the minimum length.</summary>
        public const string MinLength = "min_length";

        /// <summary>A text is longer than the maximum length.</summary>
        public const string MaxLength = "max_length";

        /// <summary>A text does not have the expected length.</summary>
        public const string Length = "length";

        /// <summary>A text is not a valid email address.</summary>
        public const string InvalidEmail = "invalid_email";

        /// <summary>A text does not match the expected format.</summary>
        public const string InvalidFormat = "invalid_format";
    }
}

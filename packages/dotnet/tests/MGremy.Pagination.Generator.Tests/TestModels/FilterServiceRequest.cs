namespace MGremy.Pagination.Generator.Tests.TestModels;

/// <summary>
///     Filter on one property of a paginated entity, optionally grouped with nested filters.
/// </summary>
/// <param name="PropertyName">
///     Dotted path of the filtered property, case-insensitive, underscores ignored (<c>userName</c>, <c>role.name</c>,
///     <c>posts.$none.title</c>, <c>posts.$count</c>).
/// </param>
/// <param name="FilterOperator">Comparison between the property and <paramref name="Value" />.</param>
/// <param name="Value">
///     Compared value, parsed with the invariant culture into the type of the property; <see langword="null" /> targets
///     null values (<see cref="Operator.Equal" /> and <see cref="Operator.NotEqual" /> only).
/// </param>
/// <param name="FilterLogic">How this filter is combined with the filters before it.</param>
/// <param name="Filters">
///     Nested filters, evaluated as a group (parentheses) and combined with this filter using the logic of their first
///     item.
/// </param>
public sealed record FilterServiceRequest(
    string PropertyName,
    FilterServiceRequest.Operator FilterOperator,
    string? Value,
    FilterServiceRequest.Logic FilterLogic,
    IEnumerable<FilterServiceRequest> Filters)
{
    /// <summary>
    ///     How a filter is combined with the filters before it.
    /// </summary>
    public enum Logic
    {
        /// <summary>Both the previous filters and this one must match.</summary>
        And = 0,

        /// <summary>The previous filters or this one must match.</summary>
        Or = 1
    }

    /// <summary>
    ///     Comparison between a property and the filter value. The operators available depend on the property type.
    /// </summary>
    public enum Operator
    {
        /// <summary>The property equals the value (every type).</summary>
        Equal = 0,

        /// <summary>The property differs from the value (every type).</summary>
        NotEqual = 1,

        /// <summary>The property is lower than the value (numbers and dates).</summary>
        LessThan = 2,

        /// <summary>The property is lower than or equal to the value (numbers and dates).</summary>
        LessThanOrEqual = 3,

        /// <summary>The property is greater than the value (numbers and dates).</summary>
        GreaterThan = 4,

        /// <summary>The property is greater than or equal to the value (numbers and dates).</summary>
        GreaterThanOrEqual = 5,

        /// <summary>The property contains the value, case-insensitive (strings).</summary>
        Contains = 6,

        /// <summary>The property does not contain the value, case-insensitive (strings).</summary>
        NotContains = 7,

        /// <summary>The property starts with the value, case-insensitive (strings).</summary>
        StartWith = 8,

        /// <summary>The property ends with the value, case-insensitive (strings).</summary>
        EndWith = 9
    }
}

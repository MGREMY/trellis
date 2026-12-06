using Microsoft.CodeAnalysis;

namespace MGremy.Pagination.Generator.Parser;

/// <summary>
///     Emits the body of a filter <c>case</c> for a scalar property (string, number, bool, enum, Guid, dates).
/// </summary>
/// <remarks>
///     <para>
///         The emitted code is inserted in a generated <c>{Entity}FilterBuilder.Build</c> method and expects two locals in
///         scope: <c>property</c> (the member access <see cref="System.Linq.Expressions.Expression" />, already bound to the
///         current target) and <c>request</c> (the <c>FilterServiceRequest</c>), plus <c>optional</c> (whether the target was
///         reached through a reference navigation, which can be missing) when emitted with
///         <c>throughReference: true</c>. It always ends with a <c>return</c> of the comparison expression.
///     </para>
///     <para>
///         Values are wrapped in a closure (<c>FilterExpressionHelper.Value</c>) so EF Core sends them as SQL parameters,
///         and converted to the property type so nullable properties can be compared.
///         Invalid input (unsupported operator, unparsable value) throws <c>InvalidPaginationRequestException</c>.
///     </para>
/// </remarks>
//
// Example: for a `DateTimeOffset? UpdatedAtUtc` property, the builder case becomes (simplified):
//
//   case "updatedatutc":
//   {
//       var property = FilterExpressionHelper.Bind((User x) => x.UpdatedAtUtc, target); // from PaginationGenerator
//
//       // --- emitted by this class ---------------------------------------------------------------------
//       if (request.Value is null)                                              // JSON null only
//           return Equal ? property IS NULL : NotEqual ? property IS NOT NULL : 400;
//
//       if (!DateTimeOffset.TryParse(request.Value, ..., out var parsed))      // "", "null", "abc" -> 400
//           throw new InvalidPaginationRequestException(...);
//       var parsedValue = parsed.ToUniversalTime();
//
//       var value = FilterExpressionHelper.Value(parsedValue, property.Type);   // @p0, typed as the property
//
//       return request.FilterOperator switch
//       {
//           Equal       => Expression.Equal(property, value),                   // x.UpdatedAtUtc == @p0
//           NotEqual    => property != null && !(property == value),            // a null never matches NotEqual
//           GreaterThan => Expression.GreaterThan(property, value),             // only for Comparable types
//           ...
//           _           => throw new InvalidPaginationRequestException(...),    // operator not allowed for the type
//       };
//   }
//
// Each supported type only differs by three things (see ScalarInfo): how request.Value is parsed, how the parsed
// value is converted, and which operators are allowed. Adding a type means adding one ScalarInfo in TryGetInfo.
//
public static class ScalarFilterEmitter
{
    /// <summary>
    ///     Generated <c>NotEqual</c> comparison. Written <c>!(property == value)</c> rather than
    ///     <c>property != value</c>: Npgsql cannot translate <c>Any(x =&gt; x != value)</c> on a collection of values,
    ///     while both forms mean the same once nulls are excluded (see <see cref="NotNullAnd" />).
    /// </summary>
    private const string NotEqual = "Expression.Not(Expression.Equal(property, value))";

    /// <summary>Operators available for a scalar type.</summary>
    private enum OperatorSet
    {
        /// <summary>Equality and case-insensitive text operators (contains, starts with, ends with).</summary>
        String,

        /// <summary>Equality and ordering operators (greater than, less than...).</summary>
        Comparable,

        /// <summary>Equality operators only.</summary>
        Equatable
    }

    /// <summary>Everything needed to emit the parsing and the comparison of one scalar type.</summary>
    private sealed class ScalarInfo(string typeName, bool isNullable, OperatorSet operators, string parse, string converted)
    {
        /// <summary>Fully qualified, non-nullable type name.</summary>
        public string TypeName { get; } = typeName;

        /// <summary>Whether the property accepts <c>null</c> (<c>Nullable&lt;T&gt;</c> or annotated string).</summary>
        public bool IsNullable { get; } = isNullable;

        /// <summary>Operators supported by the type.</summary>
        public OperatorSet Operators { get; } = operators;

        /// <summary>A boolean expression that parses <c>request.Value</c> into <c>out var parsed</c>.</summary>
        public string Parse { get; } = parse;

        /// <summary>Expression turning <c>parsed</c> into the value used in the comparison.</summary>
        public string Converted { get; } = converted;
    }

    /// <summary>
    ///     Whether <paramref name="type" /> is a scalar the generator knows how to filter on.
    /// </summary>
    /// <param name="type">Property type, nullable value types included.</param>
    public static bool IsSupported(ITypeSymbol type)
    {
        return TryGetInfo(type, out _);
    }

    /// <summary>
    ///     Emit the parsing and comparison code for a property of type <paramref name="type" />.
    /// </summary>
    /// <param name="type">Property type, nullable value types included.</param>
    /// <param name="throughReference">
    ///     Whether the emitted code can read the <c>optional</c> local: a property reached through a reference
    ///     navigation can be null even when its type is not (missing reference), so it accepts a null value and
    ///     negative operators exclude it. <c>false</c> for values that always exist (collection items, counts).
    /// </param>
    /// <returns>The code of the <c>case</c> body, or an empty string when the type is not supported.</returns>
    public static string Emit(ITypeSymbol type, bool throughReference)
    {
        if (!TryGetInfo(type, out var info)) return string.Empty;

        var optional = throughReference ? "optional" : "false";

        return info.Operators == OperatorSet.String
            ? EmitString(info, optional)
            : EmitParsed(info, optional);
    }

    /// <summary>
    ///     Emit the comparison code for the number of items of a collection (<c>"posts.$count"</c>).
    /// </summary>
    /// <remarks>
    ///     Same contract as <see cref="Emit" />: <c>property</c> is the <c>Count()</c> expression, of type <c>int</c>,
    ///     so the value is parsed as an <c>int</c> and every numeric operator is available.
    /// </remarks>
    public static string EmitCount()
    {
        return EmitParsed(new ScalarInfo("global::System.Int32", false, OperatorSet.Comparable,
            "global::System.Int32.TryParse(request.Value, CultureInfo.InvariantCulture, out var parsed)", "parsed"), "false");
    }

    /// <summary>
    ///     Code handling a JSON <c>null</c> value (<c>request.Value is null</c>), common to every type.
    /// </summary>
    /// <remarks>
    ///     Only a JSON <c>null</c> targets <c>NULL</c>: <c>""</c> and <c>"null"</c> are ordinary values. On a nullable
    ///     property, or on any property reached through a reference (a missing reference counts as <c>NULL</c>),
    ///     <c>Equal</c> becomes <c>IS NULL</c> and <c>NotEqual</c> <c>IS NOT NULL</c>; any other operator needs a value.
    ///     Otherwise, a null value is rejected.
    /// </remarks>
    /// <param name="info">Scalar description.</param>
    /// <param name="optional">Generated boolean expression: whether the target was reached through a reference.</param>
    private static string EmitNullValue(ScalarInfo info, string optional)
    {
        // Non-nullable value that always exists: a null value is always rejected
        if (!info.IsNullable && optional == "false")
            return """
                   if (request.Value is null)
                       throw new InvalidPaginationRequestException($"A value is required to filter on {request.PropertyName}");
                   """;

        var rejectNull = info.IsNullable
            ? "// Nullable property: always accepted"
            : $$"""
                if (!{{optional}})
                        throw new InvalidPaginationRequestException($"A value is required to filter on {request.PropertyName}");
                """;

        return $$"""
                 if (request.Value is null)
                 {
                     {{rejectNull}}

                     var nullable = FilterExpressionHelper.AsNullable(property);
                     var nullValue = Expression.Constant(null, nullable.Type);

                     return request.FilterOperator switch
                     {
                         FilterServiceRequest.Operator.Equal => Expression.Equal(nullable, nullValue),
                         FilterServiceRequest.Operator.NotEqual => Expression.NotEqual(nullable, nullValue),
                         _ => throw new InvalidPaginationRequestException($"Operator {request.FilterOperator} needs a value for {request.PropertyName}"),
                     };
                 }
                 """;
    }

    /// <summary>
    ///     Negative comparison (<c>NotEqual</c>, <c>NotContains</c>) with a non-null value.
    /// </summary>
    /// <remarks>
    ///     A negative comparison assumes the property is not null: on a nullable property (strings included, and any
    ///     property reached through a reference that can be missing), rows (or collection items) whose value is null
    ///     do not match, like SQL <c>&lt;&gt;</c>. Without the explicit check, EF Core applies C# semantics
    ///     (<c>null != 10</c> is true) and a null item would match <c>posts.$all.likes != 10</c>.
    /// </remarks>
    /// <param name="info">Scalar description.</param>
    /// <param name="comparison">Expression of the negative comparison, using <c>property</c> and <c>value</c>.</param>
    /// <param name="optional">Generated boolean expression: whether the target was reached through a reference.</param>
    private static string NotNullAnd(ScalarInfo info, string comparison, string optional)
    {
        var check = info.IsNullable || info.Operators == OperatorSet.String ? "true" : optional;
        return check == "false"
            ? comparison
            : $"FilterExpressionHelper.NotNullAnd(property, {comparison}, {check})";
    }

    /// <summary>
    ///     String properties: the value is used as is. Text operators are case-insensitive
    ///     (<c>lower(property) LIKE lower(value)</c> in SQL).
    /// </summary>
    private static string EmitString(ScalarInfo info, string optional)
    {
        return $$"""
                 {{EmitNullValue(info, optional)}}

                 var value = FilterExpressionHelper.Value(request.Value, property.Type);

                 return request.FilterOperator switch
                 {
                     FilterServiceRequest.Operator.Equal => Expression.Equal(property, value),
                     FilterServiceRequest.Operator.NotEqual => {{NotNullAnd(info, NotEqual, optional)}},
                     FilterServiceRequest.Operator.Contains => FilterExpressionHelper.Bind((string p, string v) => p.ToLower().Contains(v.ToLower()), property, value),
                     FilterServiceRequest.Operator.NotContains => {{NotNullAnd(info, "Expression.Not(FilterExpressionHelper.Bind((string p, string v) => p.ToLower().Contains(v.ToLower()), property, value))", optional)}},
                     FilterServiceRequest.Operator.StartWith => FilterExpressionHelper.Bind((string p, string v) => p.ToLower().StartsWith(v.ToLower()), property, value),
                     FilterServiceRequest.Operator.EndWith => FilterExpressionHelper.Bind((string p, string v) => p.ToLower().EndsWith(v.ToLower()), property, value),
                     _ => throw new InvalidPaginationRequestException($"Operator {request.FilterOperator} is not supported for {request.PropertyName}"),
                 };
                 """;
    }

    /// <summary>
    ///     Non-string properties: <c>request.Value</c> is parsed into the property type first.
    ///     A value that cannot be parsed (including <c>""</c> and <c>"null"</c>) is rejected.
    /// </summary>
    private static string EmitParsed(ScalarInfo info, string optional)
    {
        // Ordering operators are only emitted for Comparable types: for the others, they fall into the default arm
        // of the switch and are rejected at runtime (Expression.GreaterThan on a Guid would throw anyway)
        var comparisons = info.Operators == OperatorSet.Comparable
            ? """
              FilterServiceRequest.Operator.GreaterThan => Expression.GreaterThan(property, value),
              FilterServiceRequest.Operator.GreaterThanOrEqual => Expression.GreaterThanOrEqual(property, value),
              FilterServiceRequest.Operator.LessThan => Expression.LessThan(property, value),
              FilterServiceRequest.Operator.LessThanOrEqual => Expression.LessThanOrEqual(property, value),
              """
            : string.Empty;

        return $$"""
                 {{EmitNullValue(info, optional)}}

                 if (!({{info.Parse}}))
                     throw new InvalidPaginationRequestException($"Can't convert '{request.Value}' to {typeof({{info.TypeName}})} for {request.PropertyName}");
                 var parsedValue = {{info.Converted}};

                 // Closure-based value: EF Core sends it as a SQL parameter instead of inlining a literal
                 var value = FilterExpressionHelper.Value(parsedValue, property.Type);

                 return request.FilterOperator switch
                 {
                     FilterServiceRequest.Operator.Equal => Expression.Equal(property, value),
                     FilterServiceRequest.Operator.NotEqual => {{NotNullAnd(info, NotEqual, optional)}},
                     {{comparisons}}
                     _ => throw new InvalidPaginationRequestException($"Operator {request.FilterOperator} is not supported for {request.PropertyName}"),
                 };
                 """;
    }

    /// <summary>
    ///     Describe how to parse and compare <paramref name="type" />.
    /// </summary>
    /// <remarks>
    ///     Supported: <c>string</c>, <c>bool</c>, <c>int</c>, <c>long</c>, <c>decimal</c>, <c>double</c>, enums,
    ///     <see cref="System.Guid" />, <see cref="System.DateTime" />, <see cref="System.DateTimeOffset" />,
    ///     <c>DateOnly</c>, and their nullable versions. Numbers and dates are parsed with the invariant culture;
    ///     dates are converted to UTC (Npgsql only accepts UTC for <c>timestamptz</c>).
    /// </remarks>
    /// <returns><c>true</c> when the type is supported.</returns>
    private static bool TryGetInfo(ITypeSymbol type, out ScalarInfo info)
    {
        info = null!;

        var isNullable = false;
        // Nullable<T> (int?, DateTimeOffset?...): describe T and remember it is nullable. Nullable reference types
        // (string?) are not wrapped: they are detected with NullableAnnotation below.
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            isNullable = true;
            type = nullable.TypeArguments[0];
        }

        var name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        if (type.SpecialType == SpecialType.System_String)
        {
            info = new ScalarInfo("string", type.NullableAnnotation == NullableAnnotation.Annotated, OperatorSet.String,
                "", "");
            return true;
        }

        if (type.TypeKind == TypeKind.Enum)
        {
            info = new ScalarInfo(name, isNullable, OperatorSet.Equatable,
                // Defined member names only, exact case: numbers ("1") and other casings are rejected
                $"global::System.Array.IndexOf(global::System.Enum.GetNames(typeof({name})), request.Value) >= 0 && global::System.Enum.TryParse<{name}>(request.Value, false, out var parsed)",
                "parsed");
            return true;
        }

        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean:
                info = new ScalarInfo(name, isNullable, OperatorSet.Equatable,
                    "bool.TryParse(request.Value, out var parsed)", "parsed");
                return true;
            case SpecialType.System_Int32:
            case SpecialType.System_Int64:
            case SpecialType.System_Decimal:
            case SpecialType.System_Double:
                info = new ScalarInfo(name, isNullable, OperatorSet.Comparable,
                    $"{name}.TryParse(request.Value, CultureInfo.InvariantCulture, out var parsed)", "parsed");
                return true;
            case SpecialType.System_DateTime:
                info = new ScalarInfo(name, isNullable, OperatorSet.Comparable,
                    $"{name}.TryParse(request.Value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed)",
                    "parsed");
                return true;
        }

        switch (name)
        {
            case "global::System.Guid":
                info = new ScalarInfo(name, isNullable, OperatorSet.Equatable,
                    $"{name}.TryParse(request.Value, out var parsed)", "parsed");
                return true;
            case "global::System.DateTimeOffset":
                // Npgsql only accepts UTC offsets for timestamptz parameters
                info = new ScalarInfo(name, isNullable, OperatorSet.Comparable,
                    $"{name}.TryParse(request.Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)",
                    "parsed.ToUniversalTime()");
                return true;
            case "global::System.DateOnly":
                info = new ScalarInfo(name, isNullable, OperatorSet.Comparable,
                    $"{name}.TryParse(request.Value, CultureInfo.InvariantCulture, out var parsed)", "parsed");
                return true;
        }

        return false;
    }
}

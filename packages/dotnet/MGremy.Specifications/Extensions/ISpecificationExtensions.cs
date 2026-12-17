namespace MGremy.Specifications.Extensions;

/// <summary>
///     Provides fluent composition helpers for specifications.
/// </summary>
/// <remarks>
///     Every composition returns an <see cref="ISpecification{T}" />, so compositions can be chained:
///     <c>first.And(second).Not()</c>.
/// </remarks>
public static class ISpecificationExtensions
{
    /// <summary>
    ///     Combines the current specification with <paramref name="other" /> using logical AND.
    /// </summary>
    /// <typeparam name="T">Type of the object the specifications evaluate.</typeparam>
    /// <param name="specification">The left-hand specification.</param>
    /// <param name="other">The specification to combine with the current one.</param>
    /// <returns>A specification equivalent to <c>current AND other</c>.</returns>
    /// <remarks>Mirrors the <c>&amp;&amp;</c> operator: evaluated left to right, short-circuiting.</remarks>
    public static ISpecification<T> And<T>(this ISpecification<T> specification, ISpecification<T> other)
    {
        return new AndSpecification<T>(specification, other);
    }

    /// <summary>
    ///     Combines the current specification with <paramref name="other" /> using logical OR.
    /// </summary>
    /// <typeparam name="T">Type of the object the specifications evaluate.</typeparam>
    /// <param name="specification">The left-hand specification.</param>
    /// <param name="other">The specification to combine with the current one.</param>
    /// <returns>A specification equivalent to <c>current OR other</c>.</returns>
    /// <remarks>Mirrors the <c>||</c> operator: evaluated left to right, short-circuiting.</remarks>
    public static ISpecification<T> Or<T>(this ISpecification<T> specification, ISpecification<T> other)
    {
        return new OrSpecification<T>(specification, other);
    }

    /// <summary>
    ///     Negates the current specification.
    /// </summary>
    /// <typeparam name="T">Type of the object the specification evaluates.</typeparam>
    /// <param name="specification">The specification to negate.</param>
    /// <returns>A specification equivalent to <c>NOT current</c>.</returns>
    /// <remarks>
    ///     Negates the whole specification it is called on: chained at the end of a composition, it negates
    ///     the entire composition (<c>a.And(b).Not()</c> means <c>NOT (a AND b)</c>).
    ///     To negate only one operand, call <c>Not()</c> on that operand before combining:
    ///     <c>a.And(b.Not())</c> means <c>a AND NOT b</c>.
    /// </remarks>
    public static ISpecification<T> Not<T>(this ISpecification<T> specification)
    {
        return new NotSpecification<T>(specification);
    }
}

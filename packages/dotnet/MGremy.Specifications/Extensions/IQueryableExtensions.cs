namespace MGremy.Specifications.Extensions;

/// <summary>
///     Provides query extensions that apply specifications to <see cref="IQueryable" /> sources.
/// </summary>
/// <remarks>
///     Works with any LINQ provider, not only EF Core.
/// </remarks>
public static class IQueryableExtensions
{
    /// <summary>
    ///     Filters the query with the predicate exposed by <paramref name="spec" />.
    /// </summary>
    /// <typeparam name="T">Type of the elements in the source query.</typeparam>
    /// <param name="query">The source query.</param>
    /// <param name="spec">The specification to apply.</param>
    /// <returns>
    ///     A new <see cref="IQueryable{T}" /> with the specification applied as a filter.
    /// </returns>
    /// <remarks>
    ///     Execution stays deferred, and the predicate is translated by the query provider (for example to SQL by
    ///     EF Core) instead of being evaluated in memory. Other operators can be chained after it.
    /// </remarks>
    public static IQueryable<T> Spec<T>(this IQueryable<T> query, ISpecification<T> spec)
    {
        return query.Where(spec.Criteria);
    }
}

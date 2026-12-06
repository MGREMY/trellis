using System.Linq.Expressions;
using MGremy.Specifications.Helpers;

namespace MGremy.Specifications;

/// <summary>
///     Specification that combines two specifications with a logical AND.
/// </summary>
/// <typeparam name="T">Type of the object the specification evaluates.</typeparam>
/// <remarks>
///     The combined predicate stays an expression tree, so query providers (for example EF Core) can translate it.
///     Both operands are left untouched and can be reused in other compositions.
/// </remarks>
public sealed class AndSpecification<T> : ISpecification<T>
{
    private readonly ISpecification<T> _left;
    private readonly ISpecification<T> _right;

    /// <summary>
    ///     Initializes a new instance of the <see cref="AndSpecification{T}" /> class.
    /// </summary>
    /// <param name="left">The left-hand specification.</param>
    /// <param name="right">The right-hand specification.</param>
    public AndSpecification(ISpecification<T> left, ISpecification<T> right)
    {
        _left = left;
        _right = right;
    }

    /// <summary>
    ///     Gets the predicate representing <c>left AND right</c>.
    /// </summary>
    public Expression<Func<T, bool>> Criteria => ExpressionHelper.And(_left.Criteria, _right.Criteria);
}

/// <summary>
///     Specification that combines two specifications with a logical OR.
/// </summary>
/// <typeparam name="T">Type of the object the specification evaluates.</typeparam>
public sealed class OrSpecification<T> : ISpecification<T>
{
    private readonly ISpecification<T> _left;
    private readonly ISpecification<T> _right;

    /// <summary>
    ///     Initializes a new instance of the <see cref="OrSpecification{T}" /> class.
    /// </summary>
    /// <param name="left">The left-hand specification.</param>
    /// <param name="right">The right-hand specification.</param>
    public OrSpecification(ISpecification<T> left, ISpecification<T> right)
    {
        _left = left;
        _right = right;
    }

    /// <summary>
    ///     Gets the predicate representing <c>left OR right</c>.
    /// </summary>
    public Expression<Func<T, bool>> Criteria => ExpressionHelper.Or(_left.Criteria, _right.Criteria);
}

/// <summary>
///     Specification that negates another specification.
/// </summary>
/// <typeparam name="T">Type of the object the specification evaluates.</typeparam>
public sealed class NotSpecification<T> : ISpecification<T>
{
    private readonly ISpecification<T> _specification;

    /// <summary>
    ///     Initializes a new instance of the <see cref="NotSpecification{T}" /> class.
    /// </summary>
    /// <param name="specification">The specification to negate.</param>
    public NotSpecification(ISpecification<T> specification)
    {
        _specification = specification;
    }

    /// <summary>
    ///     Gets the predicate representing <c>NOT operand</c>.
    /// </summary>
    public Expression<Func<T, bool>> Criteria
    {
        get
        {
            // Read once: body and parameters must come from the same expression tree instance.
            var criteria = _specification.Criteria;
            return Expression.Lambda<Func<T, bool>>(
                Expression.Not(criteria.Body),
                criteria.Parameters);
        }
    }
}
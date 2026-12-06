namespace MGremy.Pagination.Generator.Tests.TestModels;

/// <summary>
///     Sort on one property of a paginated entity.
/// </summary>
/// <param name="PropertyName">
///     Dotted path of the sorted property, case-insensitive, underscores ignored (<c>userName</c>, <c>role.name</c>).
/// </param>
/// <param name="IsDescending"><see langword="true" /> to sort in descending order, <see langword="false" /> for ascending.</param>
public sealed record SortServiceRequest(string PropertyName, bool IsDescending);

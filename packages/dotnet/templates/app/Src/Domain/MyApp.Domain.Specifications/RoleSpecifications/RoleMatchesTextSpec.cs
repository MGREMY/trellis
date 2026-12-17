using System.Linq.Expressions;
using MGremy.Specifications;
using MyApp.Domain.Models.Models;

namespace MyApp.Domain.Specifications.RoleSpecifications;

/// <summary>The name contains the text, whatever the case.</summary>
public sealed class RoleMatchesTextSpec : ISpecification<Role>
{
    private readonly string _text;

    public Expression<Func<Role, bool>> Criteria => x => x.Name.ToLower().Contains(_text);

    public RoleMatchesTextSpec(string text)
    {
        _text = text.ToLowerInvariant();
    }
}

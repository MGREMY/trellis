using System.Linq.Expressions;
using MGremy.Specifications;
using MyApp.Domain.Models.Models;

namespace MyApp.Domain.Specifications.RoleSpecifications;

public sealed class RoleHasNameSpec : ISpecification<Role>
{
    private readonly string _name;

    public Expression<Func<Role, bool>> Criteria => x => x.Name == _name;

    public RoleHasNameSpec(string name)
    {
        _name = name;
    }
}

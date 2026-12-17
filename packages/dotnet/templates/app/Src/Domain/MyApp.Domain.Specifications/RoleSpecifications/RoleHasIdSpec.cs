using System.Linq.Expressions;
using MGremy.Specifications;
using MyApp.Domain.Models.Models;

namespace MyApp.Domain.Specifications.RoleSpecifications;

public sealed class RoleHasIdSpec : ISpecification<Role>
{
    private readonly Guid _id;

    public Expression<Func<Role, bool>> Criteria => x => x.Id == _id;

    public RoleHasIdSpec(Guid id)
    {
        _id = id;
    }
}

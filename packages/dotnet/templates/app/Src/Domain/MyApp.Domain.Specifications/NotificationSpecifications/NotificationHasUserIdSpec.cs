using System.Linq.Expressions;
using MGremy.Specifications;
using MyApp.Domain.Models.Models;

namespace MyApp.Domain.Specifications.NotificationSpecifications;

public sealed class NotificationHasUserIdSpec : ISpecification<Notification>
{
    private readonly Guid _userId;

    public Expression<Func<Notification, bool>> Criteria => x => x.UserId == _userId;

    public NotificationHasUserIdSpec(Guid userId)
    {
        _userId = userId;
    }
}

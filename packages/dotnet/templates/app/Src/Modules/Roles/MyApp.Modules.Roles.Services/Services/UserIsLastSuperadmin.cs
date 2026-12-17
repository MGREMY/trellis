using MGremy.Platform.Abstractions.Services;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models;
using MyApp.Domain.Specifications.RoleSpecifications;
using MyApp.Modules.Roles.Abstractions.Services;

namespace MyApp.Modules.Roles.Services.Services;

internal sealed class UserIsLastSuperadmin : IUserIsLastSuperadmin
{
    private readonly AppDbContext _db;

    public UserIsLastSuperadmin(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<bool>> ExecuteAsync(Guid userId, CancellationToken ct = default)
    {
        var superadminIds = await _db.Roles
            .Spec(new RoleHasNameSpec(ModelConstant.SuperadminRole))
            .SelectMany(x => x.Users)
            .Select(x => x.UserId)
            // A deleted user keeps their roles until the Worker handles the message: they do not count
            .Where(x => _db.Users.Any(y => y.Id == x))
            .OrderBy(x => x)
            // Two are enough to know that there is another one
            .Take(2)
            .ToArrayAsync(ct);

        return superadminIds is [var lastId] && lastId == userId;
    }
}

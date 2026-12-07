using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Services;

internal sealed class UserIsLastSuperadmin : IUserIsLastSuperadmin
{
    private readonly AppDbContext _db;

    public UserIsLastSuperadmin(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResponse<bool>> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        var superadmins = await _db.Roles
            .Where(x => x.Name == Superadmin.RoleName)
            .SelectMany(x => x.Users)
            .Select(x => x.UserId)
            .OrderBy(x => x)
            .Take(2)
            .ToArrayAsync(ct);

        return superadmins is [var last] && last == query;
    }
}

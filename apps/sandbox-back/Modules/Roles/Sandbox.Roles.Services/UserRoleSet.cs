using MGremy.Platform.Abstractions.Caching;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;
using Sandbox.Users.Abstractions;

namespace Sandbox.Roles.Services;

internal sealed class UserRoleSet : IUserRoleSet
{
    private readonly AppDbContext _db;
    private readonly IUserGetById _userGetById;
    private readonly ICacheService _cache;

    public UserRoleSet(
        AppDbContext db,
        IUserGetById userGetById,
        [FromKeyedServices(RolesModule.Id)] ICacheService cache)
    {
        _db = db;
        _userGetById = userGetById;
        _cache = cache;
    }

    public async Task<ServiceResponse> ExecuteAsync(IUserRoleSet.Request query, CancellationToken ct = default)
    {
        if (await _db.Roles.FirstOrDefaultAsync(x => x.Id == query.RoleId, ct) is not { } role)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        if (await _userGetById.ExecuteAsync(query.UserId, ct) is ServiceErrorResponse error) return error;

        var existing = await _db.UserRoles.FindAsync([query.UserId, query.RoleId], ct);
        if (existing is not null == query.Assigned) return new ServiceSuccessResponse();

        if (existing is null)
        {
            _db.UserRoles.Add(new UserRole { UserId = query.UserId, RoleId = query.RoleId });
        }
        else
        {
            if (role.Name == Superadmin.RoleName && await _db.UserRoles.CountAsync(x => x.RoleId == role.Id, ct) == 1)
                return ServiceErrorResponse.Conflict(RolesErrors.LastSuperadmin);

            _db.UserRoles.Remove(existing);
            // Checks the version of the role: of two superadmins removed at the same time, the second one is a conflict
            _db.Entry(role).Property(x => x.Name).IsModified = true;
        }

        await _db.SaveChangesAsync(ct);
        await _cache.RemoveAsync(RoleProjection.UserKey(query.UserId), ct);

        return new ServiceSuccessResponse();
    }
}

using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Caching.Abstractions;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Models;
using MyApp.Domain.Specifications.RoleSpecifications;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Contracts;
using MyApp.Modules.Users.Abstractions.Services;

namespace MyApp.Modules.Roles.Services.Services;

internal sealed class RoleSetUser : IRoleSetUser
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;
    private readonly IUserGetById _userGetById;

    public RoleSetUser(
        AppDbContext db,
        IUserGetById userGetById,
        [FromKeyedServices(RolesModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _userGetById = userGetById;
        _cacheService = cacheService;
    }

    public async Task<ServiceResponse> ExecuteAsync(IRoleSetUser.Request query, CancellationToken ct = default)
    {
        var role = await _db.Roles
            .Spec(new RoleHasIdSpec(query.RoleId))
            .FirstOrDefaultAsync(ct);

        if (role is null)
            return ServiceErrorResponse.NotFound(RolesErrors.NotFound);

        if (await _userGetById.ExecuteAsync(query.UserId, ct) is ServiceErrorResponse error)
            return error;

        var userRole = await _db.UserRoles
            .FirstOrDefaultAsync(x => x.RoleId == role.Id && x.UserId == query.UserId, ct);

        if (userRole is not null == query.Granted)
            return new ServiceSuccessResponse();

        if (userRole is null)
        {
            _db.UserRoles.Add(new UserRole { UserId = query.UserId, RoleId = role.Id });
        }
        else
        {
            if (role.Name == ModelConstant.SuperadminRole
                // A deleted user keeps their roles until the Worker handles the message: they do not count
                && await _db.UserRoles.CountAsync(
                    x => x.RoleId == role.Id && _db.Users.Any(y => y.Id == x.UserId), ct) == 1)
                return ServiceErrorResponse.Conflict(RolesErrors.LastSuperadmin);

            _db.UserRoles.Remove(userRole);
            // Checks the version of the role: of two superadmins removed at the same time, the second one is a conflict
            _db.Entry(role).Property(x => x.Name).IsModified = true;
        }

        await _db.SaveChangesAsync(ct);
        await _cacheService.RemoveAsync(RolesConstant.Cache.UserPermissionsKey(query.UserId), ct);

        return new ServiceSuccessResponse();
    }
}

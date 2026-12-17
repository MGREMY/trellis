using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Caching.Abstractions;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.Models;
using MyApp.Domain.Specifications.UserSpecifications;
using MyApp.Modules.Users.Abstractions.Services;
using MyApp.Modules.Users.Contracts;

namespace MyApp.Modules.Users.Services.Services;

internal sealed class UserGetIdByAuthId : IUserGetIdByAuthId
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;

    public UserGetIdByAuthId(AppDbContext db, [FromKeyedServices(UsersModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _cacheService = cacheService;
    }

    public async Task<ServiceResponse<Guid>> ExecuteAsync(string authId, CancellationToken ct = default)
    {
        // Cached: read by every request
        var id = await _cacheService.GetOrSetAsync(
            key: UsersConstant.Cache.UserIdKey(authId),
            factory: async token => await _db.Users
                .Spec(new UserHasAuthIdSpec(authId))
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(token),
            ct: ct);

        if (id is null)
            return ServiceErrorResponse.NotFound(UsersErrors.NotFound);

        return id.Value;
    }
}

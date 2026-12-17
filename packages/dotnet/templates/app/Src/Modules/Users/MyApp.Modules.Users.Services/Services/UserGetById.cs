using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Caching.Abstractions;
using MGremy.Specifications.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.Models;
using MyApp.Domain.Specifications.UserSpecifications;
using MyApp.Modules.Users.Abstractions.Responses;
using MyApp.Modules.Users.Abstractions.Services;
using MyApp.Modules.Users.Contracts;
using MyApp.Modules.Users.Services.ServiceProjections;

namespace MyApp.Modules.Users.Services.Services;

internal sealed class UserGetById : IUserGetById
{
    private readonly ICacheService _cacheService;
    private readonly AppDbContext _db;

    public UserGetById(AppDbContext db, [FromKeyedServices(UsersModule.Id)] ICacheService cacheService)
    {
        _db = db;
        _cacheService = cacheService;
    }

    public async Task<ServiceResponse<UserServiceResponse>> ExecuteAsync(Guid id, CancellationToken ct = default)
    {
        var cachedUser = await _cacheService.GetOrSetAsync(
            key: UsersConstant.Cache.UserKey(id),
            factory: async token => await _db.Users
                .Spec(new UserHasIdSpec(id))
                .Select(UserProjection.ToCacheUser)
                .FirstOrDefaultAsync(token),
            ct: ct);

        if (cachedUser is null)
            return ServiceErrorResponse.NotFound(UsersErrors.NotFound);

        return (UserServiceResponse)cachedUser;
    }
}

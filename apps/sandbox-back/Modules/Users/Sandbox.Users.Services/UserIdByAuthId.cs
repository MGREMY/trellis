using MGremy.Platform.Abstractions.Caching;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain;
using Sandbox.Domain.Users;
using Sandbox.Users.Abstractions;
using Sandbox.Users.Contracts;

namespace Sandbox.Users.Services;

internal sealed class UserIdByAuthId : IUserIdByAuthId
{
    private readonly AppDbContext _db;
    private readonly ICacheService _cache;

    public UserIdByAuthId(AppDbContext db, [FromKeyedServices(UsersModule.Id)] ICacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<ServiceResponse<Guid>> ExecuteAsync(string query, CancellationToken ct = default)
    {
        var id = await _cache.GetOrSetAsync(
            UserProjection.AuthIdKey(query),
            async token => await _db.Users.Where(x => x.AuthId == query).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(token),
            ct: ct);

        return id is { } found ? found : ServiceErrorResponse.NotFound(UsersErrors.NotFound);
    }
}

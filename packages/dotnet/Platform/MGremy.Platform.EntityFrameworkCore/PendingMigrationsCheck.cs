using MGremy.Platform.Abstractions.Startup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.EntityFrameworkCore;

/// <summary>
///     Refuses to start on a database that is not up to date. The EF Core tools build the host without starting it, so
///     they are not blocked.
/// </summary>
/// <typeparam name="TDbContext">The context to check.</typeparam>
internal sealed class PendingMigrationsCheck<TDbContext> : IStartupCheck
    where TDbContext : DbContext
{
    private readonly IServiceProvider _services;

    public PendingMigrationsCheck(IServiceProvider services)
    {
        _services = services;
    }

    public async Task<IReadOnlyList<string>> CheckAsync(CancellationToken ct)
    {
        // Not registered when its module is disabled: there is nothing to check then
        if (_services.GetService<TDbContext>() is not { } context || !context.Database.IsRelational())
            return [];

        var pending = await context.Database.GetPendingMigrationsAsync(ct);

        return [.. pending.Select(x => $"The migration '{x}' of {typeof(TDbContext).Name} is not applied to the database.")];
    }
}

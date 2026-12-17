using MGremy.Platform.Abstractions.Startup.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.EntityFrameworkCore.Extensions;

/// <summary>
///     Checks the databases of a host at startup.
/// </summary>
public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Refuses to start while the database of <typeparamref name="TDbContext" /> has pending migrations. Called by
        ///     the hosts using the database, such as the API and the Worker; never by the one applying the migrations,
        ///     which could not start to apply them. A context that is not registered, because its module is disabled, is
        ///     not checked.
        /// </summary>
        /// <typeparam name="TDbContext">The context to check.</typeparam>
        /// <returns>The service collection.</returns>
        /// <example>
        ///     <code>
        /// builder.Services.AddPendingMigrationsCheck&lt;BlogsDbContext>();
        ///     </code>
        /// </example>
        public IServiceCollection AddPendingMigrationsCheck<TDbContext>()
            where TDbContext : DbContext
        {
            return services.AddStartupCheck<PendingMigrationsCheck<TDbContext>>();
        }
    }
}

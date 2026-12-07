using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Sandbox.Domain;

public static class PersistenceExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers the <see cref="AppDbContext" /> on PostgreSQL.</summary>
        /// <remarks>No <c>EnableRetryOnFailure</c>: the outbox writes the messages in the transaction of the save.</remarks>
        public IServiceCollection AddPersistence(string connectionString)
        {
            return services.AddDbContextPool<AppDbContext>(options => options
                .UseLazyLoadingProxies()
                .UseNpgsql(connectionString));
        }
    }
}

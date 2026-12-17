using MGremy.Platform.EntityFrameworkCore.Extensions;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Extensions;

namespace MyApp.Host.Api.Extension.Configuration;

public static class PersistenceConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Register the database. The API never migrates it: it refuses to start until the Migrator did.
        /// </summary>
        public TBuilder AddAppPersistence()
        {
            builder.Services
                .AddMyAppPersistence(sp => sp.GetAppOption().Database.ConnectionString)
                .AddPendingMigrationsCheck<AppDbContext>();

            return builder;
        }
    }
}

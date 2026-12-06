using Microsoft.EntityFrameworkCore;

namespace MGremy.Tests.Shared.Database;

public static class DatabaseSchema
{
    /// <summary>
    /// Creates the schema of <paramref name="context"/>: applies the migrations (SQL scripts included) when the model
    /// has some, otherwise creates it from the model (a test model can have none).
    /// </summary>
    /// <param name="context">Context whose migrations (or model) define the schema, connected to the database to create it in.</param>
    /// <param name="ct">Cancellation token of the creation.</param>
    public static async Task CreateAsync(DbContext context, CancellationToken ct = default)
    {
        if (context.Database.GetMigrations().Any())
            await context.Database.MigrateAsync(ct);
        else
            await context.Database.EnsureCreatedAsync(ct);
    }
}

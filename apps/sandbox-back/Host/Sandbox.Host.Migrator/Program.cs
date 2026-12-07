using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.ServiceDefaults;

// Applies the migrations then exits. The other hosts refuse to start on a database that is not up to date.
var builder = Host.CreateApplicationBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddPersistence(
    builder.Configuration["Migrator:Database:ConnectionString"] is { Length: > 0 } connectionString
        ? connectionString
        : throw new InvalidOperationException("Missing configuration: Migrator:Database:ConnectionString"));

using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

await db.Database.MigrateAsync();
await Superadmin.EnsureCreatedAsync(db);

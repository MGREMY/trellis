using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MyApp.Domain.Models;
using MyApp.Domain.Models.Extensions;
using MyApp.Domain.Models.Models;
using MyApp.Host.Migrator;
using ServiceDefaults;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

builder.Services
    .AddOptions<MigratorOption>()
    .BindConfiguration(MigratorOption.SectionKey)
    .Validate(
        x => !string.IsNullOrWhiteSpace(x.Database.ConnectionString),
        $"Missing configuration: {MigratorOption.SectionKey}:Database:ConnectionString");
builder.Services.AddMyAppPersistence(sp =>
    sp.GetRequiredService<IOptions<MigratorOption>>().Value.Database.ConnectionString);

using var host = builder.Build();

// The host is never started: the migrations and the superadmin role are the only things to run
await using var scope = host.Services.CreateAsyncScope();
var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

// Includes the SQL scripts of the migrations (see SqlScriptMigration)
await dbContext.Database.MigrateAsync();

if (!await dbContext.Roles.AnyAsync(x => x.Name == ModelConstant.SuperadminRole))
{
    var superadmin = new Role
    {
        Name = ModelConstant.SuperadminRole,
        IsSystem = true
    };

    dbContext.Roles.Add(superadmin);
    dbContext.RolePermissions.Add(new RolePermission
    {
        RoleId = superadmin.Id,
        Key = ModelConstant.AllPermissions
    });

    await dbContext.SaveChangesAsync();
}

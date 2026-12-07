using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations.Design;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain.SqlScriptMigrations;

namespace Sandbox.Host.Migrator;

/// <summary>
///     Design-time migration code generator: makes every migration created by <c>dotnet ef migrations add</c>
///     inherit <see cref="SqlScriptMigration" /> instead of <c>Migration</c>, so generated files never need manual edits.
/// </summary>
internal sealed class SqlScriptMigrationsGenerator(
    MigrationsCodeGeneratorDependencies dependencies,
    CSharpMigrationsGeneratorDependencies csharpDependencies)
    : CSharpMigrationsGenerator(dependencies, csharpDependencies)
{
    public override string GenerateMigration(
        string? migrationNamespace,
        string migrationName,
        IReadOnlyList<MigrationOperation> upOperations,
        IReadOnlyList<MigrationOperation> downOperations)
    {
        var code = base.GenerateMigration(migrationNamespace, migrationName, upOperations, downOperations);

        // Not the whole declaration: EF Core chooses the name of the class, which is not always the one of the migration
        const string baseClass = " : Migration";
        if (!code.Contains(baseClass, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"The base class of the migration '{migrationName}' was not found: its SQL scripts would never run.");

        return code.Replace(baseClass, $" : global::{typeof(SqlScriptMigration).FullName}");
    }
}

/// <summary>
///     Registers the design-time services, which the EF Core tools look for in the startup project.
/// </summary>
public sealed class SqlScriptDesignTimeServices : IDesignTimeServices
{
    public void ConfigureDesignTimeServices(IServiceCollection services)
    {
        services.AddSingleton<IMigrationsCodeGenerator, SqlScriptMigrationsGenerator>();
    }
}

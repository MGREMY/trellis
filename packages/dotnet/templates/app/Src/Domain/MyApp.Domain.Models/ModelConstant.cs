namespace MyApp.Domain.Models;

public static class ModelConstant
{
    public const string SoftDeletionFilter = nameof(SoftDeletionFilter);

    /// <summary>The project of the migrations, given by its name: it references this one.</summary>
    public const string MigrationsAssembly = "MyApp.Domain.Migrations";

    /// <summary>Name of the role with every permission, created by the Migrator.</summary>
    public const string SuperadminRole = "superadmin";

    /// <summary>The permission that stands for all of them.</summary>
    public const string AllPermissions = "*";
}

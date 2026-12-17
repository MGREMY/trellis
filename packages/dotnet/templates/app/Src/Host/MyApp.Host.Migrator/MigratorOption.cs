namespace MyApp.Host.Migrator;

/// <summary>
///     Configuration schema of the Migrator, bound from the <see cref="SectionKey" /> section.
/// </summary>
public sealed class MigratorOption
{
    public const string SectionKey = "Migrator";

    public MigratorDatabaseOption Database { get; set; } = new();
}

public sealed class MigratorDatabaseOption
{
    public string ConnectionString { get; set; } = string.Empty;
}

namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Tests.TestInfrastructure;

/// <summary>Integration classes share one PostgreSQL container and run one after the other, each test in its own database.</summary>
[CollectionDefinition(Name)]
public sealed class DatabaseCollection
{
    public const string Name = "Database";
}

using MGremy.Platform.Abstractions.Modules;

namespace MGremy.Platform.Caching.Abstractions.Tests.TestInfrastructure;

public abstract class StubDefinition : IModuleDefinition
{
    public abstract string Id { get; }
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

public sealed class AlphaDefinition : StubDefinition
{
    public const string ModuleId = "alpha";

    public override string Id => ModuleId;
}

public sealed class BetaDefinition : StubDefinition
{
    public const string ModuleId = "beta";

    public override string Id => ModuleId;
}

/// <summary>A module that does not ask for a cache.</summary>
public sealed class PlainDefinition : StubDefinition
{
    public const string ModuleId = "plain";

    public override string Id => ModuleId;
}

using MGremy.Platform.Abstractions.Modules;

namespace MGremy.Platform.Caching.FusionCache.Redis.Tests.TestInfrastructure;

public static class AlphaModule
{
    public const string Id = "alpha";
}

public static class BetaModule
{
    public const string Id = "beta";
}

public static class PlainModule
{
    public const string Id = "plain";
}

public abstract class StubDefinition : IModuleDefinition
{
    public abstract string Id { get; }
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

public sealed class AlphaDefinition : StubDefinition
{
    public override string Id => AlphaModule.Id;
}

public sealed class BetaDefinition : StubDefinition
{
    public override string Id => BetaModule.Id;
}

/// <summary>A module that does not ask for a cache.</summary>
public sealed class PlainDefinition : StubDefinition
{
    public override string Id => PlainModule.Id;
}

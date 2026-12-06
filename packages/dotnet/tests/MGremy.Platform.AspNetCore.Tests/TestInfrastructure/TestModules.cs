using MGremy.Platform.Abstractions.Modules;

namespace MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

public sealed class AlphaDefinition : IModuleDefinition
{
    public const string Read = "alpha:read";
    public const string Write = "alpha:write";

    public string Id => "alpha";
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [Read, Write];
}

public sealed class BetaDefinition : IModuleDefinition
{
    public string Id => "beta";
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => ["beta:read"];
}

using MGremy.Platform.Abstractions.Modules;

namespace MGremy.Platform.EntityFrameworkCore.Tests.TestInfrastructure;

public sealed class AlphaDefinition : IModuleDefinition
{
    public string Id => "alpha";
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

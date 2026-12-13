using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules;
using MGremy.Platform.Modules.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Messaging.Abstractions.Tests.TestInfrastructure;

/// <summary>A host with the modules alpha and beta, both active, and the settings a test adds.</summary>
public static class TestHost
{
    public static IHost Build(Action<ModuleDeclarations> modules, Dictionary<string, string?>? settings = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Modules:Alpha:Enabled"] = "true",
            ["Modules:Beta:Enabled"] = "true"
        });
        builder.Configuration.AddInMemoryCollection(settings ?? []);
        builder.AddModules(modules);

        return builder.Build();
    }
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
    public const string ModuleId = "alpha";

    public override string Id => ModuleId;
}

public sealed class BetaDefinition : StubDefinition
{
    public const string ModuleId = "beta";

    public override string Id => ModuleId;
}

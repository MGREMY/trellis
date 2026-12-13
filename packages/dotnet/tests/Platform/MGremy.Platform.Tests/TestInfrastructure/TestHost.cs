using MGremy.Platform.Modules;
using MGremy.Platform.Modules.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Tests.TestInfrastructure;

/// <summary>A host with no default configuration source, so that a test controls every setting.</summary>
public static class TestHost
{
    public static HostApplicationBuilder CreateBuilder(
        IReadOnlyDictionary<string, string?>? settings = null,
        string environment = "Production")
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings
        {
            DisableDefaults = true,
            EnvironmentName = environment
        });

        builder.Configuration.AddInMemoryCollection(settings ?? new Dictionary<string, string?>());

        return builder;
    }

    /// <summary>Adds the modules and builds the host.</summary>
    public static IHost Build(Action<ModuleDeclarations> modules, IReadOnlyDictionary<string, string?>? settings = null)
    {
        var builder = CreateBuilder(settings);
        builder.AddModules(modules);

        return builder.Build();
    }

    public static Dictionary<string, string?> Enabled(params string[] sections)
    {
        return sections.ToDictionary(x => $"{x}:Enabled", string? (_) => "true");
    }
}

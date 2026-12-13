using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules.Extensions;
using MGremy.Platform.Storage.Abstractions.Extensions;
using MGremy.Platform.Storage.S3.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Storage.S3.Tests.TestInfrastructure;

/// <summary>A host with the modules alpha and beta, both active, on the default storage in S3.</summary>
public static class S3Host
{
    public static IHost Build(Action<S3Option> configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Modules:Alpha:Enabled"] = "true",
            ["Modules:Beta:Enabled"] = "true"
        });
        builder.Services.AddStorage(s => s.UseS3(configure));
        builder.AddModules(m => m
            .Module<AlphaDefinition>(module => module.AddStorage())
            .Module<BetaDefinition>(module => module.AddStorage()));

        return builder.Build();
    }
}

public sealed class AlphaDefinition : IModuleDefinition
{
    public const string ModuleId = "alpha";

    public string Id => ModuleId;
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

public sealed class BetaDefinition : IModuleDefinition
{
    public const string ModuleId = "beta";

    public string Id => ModuleId;
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

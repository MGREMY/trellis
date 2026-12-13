using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Services;

namespace MGremy.Platform.TestModules.Samples;

public sealed class SamplesModuleDefinition : IModuleDefinition
{
    public string Id => SamplesModule.Id;
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => SamplesPermissions.All;
}

public interface ISampleService : IServiceAsync<Guid, int>;

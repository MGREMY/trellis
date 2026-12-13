using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Modules;

internal sealed class ModuleBuilder : IModuleBuilder
{
    private readonly List<string> _problems = [];

    public string ModuleId { get; }

    public IServiceCollection Services { get; }

    public IConfigurationSection Configuration { get; }

    /// <summary>Gets the problems reported while the module registered.</summary>
    public IReadOnlyList<string> Problems => _problems;

    public ModuleBuilder(string moduleId, IServiceCollection services, IConfigurationSection configuration)
    {
        ModuleId = moduleId;
        Services = services;
        Configuration = configuration;
    }

    public void ReportProblem(string problem)
    {
        _problems.Add(problem);
    }
}

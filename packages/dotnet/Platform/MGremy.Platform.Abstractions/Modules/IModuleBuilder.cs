using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Abstractions.Modules;

/// <summary>
///     Registers an active module in the host: its services, and what the platform packages add to it, such as the
///     messages it handles. A package adds its own methods to it.
/// </summary>
public interface IModuleBuilder
{
    /// <summary>Gets the identifier of the module.</summary>
    string ModuleId { get; }

    /// <summary>Gets the service collection of the host.</summary>
    IServiceCollection Services { get; }

    /// <summary>Gets the configuration section of the module, such as <c>Modules:BlogPosts</c>.</summary>
    IConfigurationSection Configuration { get; }

    /// <summary>
    ///     Reports a wrong setting of the module. The host refuses to start, listing it with the problems of the other
    ///     modules.
    /// </summary>
    /// <param name="problem">What is wrong and how to fix it.</param>
    void ReportProblem(string problem);
}

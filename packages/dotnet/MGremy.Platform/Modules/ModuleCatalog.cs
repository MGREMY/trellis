using System.Reflection;
using MGremy.Platform.Abstractions.Modules;

namespace MGremy.Platform.Modules;

/// <summary>
///     The modules declared by the host, active or not. Registered as a singleton by <c>AddModules</c>.
/// </summary>
/// <remarks>
///     The module of a type is found by the name of its assembly: <c>MyApp.Blogs.Contracts</c> and
///     <c>MyApp.Blogs.Abstractions</c> belong to the module whose definition is in one of them.
/// </remarks>
public sealed class ModuleCatalog
{
    // A reference from the definition to the Contracts would not do: the compiler drops it when only constants are
    // used. Names also avoid loading anything else of a disabled module.
    private static readonly string[] ProjectSuffixes = [".Abstractions", ".Contracts"];

    private readonly ILookup<string, string> _idsByProject;

    /// <summary>Gets the definitions of the declared modules, active or not.</summary>
    public IReadOnlyList<IModuleDefinition> Modules { get; }

    internal ModuleCatalog(IReadOnlyList<IModuleDefinition> modules)
    {
        Modules = modules;
        _idsByProject = modules.ToLookup(x => GetProject(x.GetType().Assembly), x => x.Id);
    }

    /// <summary>Gets the identifier of the module declaring a type in its Contracts or its Abstractions.</summary>
    /// <param name="type">The type, such as a message or a service contract.</param>
    /// <returns>The identifier of the module.</returns>
    /// <exception cref="InvalidOperationException">The assembly of the type belongs to no declared module, or to several.</exception>
    public string GetModuleId(Type type)
    {
        var assembly = type.Assembly;

        return _idsByProject[GetProject(assembly)].ToArray() switch
        {
            [var id] => id,
            [] => throw new InvalidOperationException(
                $"The assembly '{assembly.GetName().Name}' of '{type}' belongs to no module declared in AddModules. " +
                "A module declares its messages and services in its Contracts or its Abstractions, next to its definition."),
            var ids => throw new InvalidOperationException(
                $"The assembly '{assembly.GetName().Name}' of '{type}' belongs to several modules ({string.Join(", ", ids)}). " +
                "Each module needs its own Contracts and Abstractions.")
        };
    }

    private static string GetProject(Assembly assembly)
    {
        var name = assembly.GetName().Name!;
        var suffix = ProjectSuffixes.FirstOrDefault(x => name.EndsWith(x, StringComparison.Ordinal));

        return suffix is null ? name : name[..^suffix.Length];
    }
}

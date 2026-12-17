namespace MGremy.Platform.Abstractions.Modules;

/// <summary>
///     Describes a module: its identity, the modules it depends on and the permissions it exposes.
/// </summary>
public interface IModuleDefinition
{
    /// <summary>Gets the unique identifier of the module, in lowercase kebab-case.</summary>
    string Id { get; }

    /// <summary>Gets the identifiers of the modules that must be active for this module to start.</summary>
    IReadOnlyList<string> Requires { get; }

    /// <summary>Gets the identifiers of the modules this module can use when they are active.</summary>
    IReadOnlyList<string> Optional { get; }

    /// <summary>Gets the permission keys defined by the module.</summary>
    IReadOnlyList<string> Permissions { get; }
}

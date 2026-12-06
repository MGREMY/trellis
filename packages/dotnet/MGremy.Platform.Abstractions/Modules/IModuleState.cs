namespace MGremy.Platform.Abstractions.Modules;

/// <summary>
///     Tells which modules are available in the current application. A module is active when it is local or remote.
/// </summary>
public interface IModuleState
{
    /// <summary>Gets the definitions of the active modules.</summary>
    IReadOnlyList<IModuleDefinition> ActiveModules { get; }

    /// <summary>Gets the status of a module.</summary>
    /// <param name="id">The module identifier.</param>
    /// <returns>The status of the module, <see cref="ModuleStatus.Disabled" /> when it is unknown.</returns>
    ModuleStatus GetStatus(string id);

    /// <summary>Tells whether a module is active.</summary>
    /// <param name="id">The module identifier.</param>
    /// <returns><c>true</c> when the module is local or remote.</returns>
    bool IsActive(string id);

    /// <summary>Tells whether the module owning the assembly of <typeparamref name="T" /> is active.</summary>
    /// <typeparam name="T">A type declared by the module, such as one of its services or messages.</typeparam>
    /// <returns><c>true</c> when the module is local or remote.</returns>
    bool IsActive<T>();
}

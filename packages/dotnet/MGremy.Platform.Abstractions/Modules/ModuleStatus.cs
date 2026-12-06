namespace MGremy.Platform.Abstractions.Modules;

/// <summary>
///     How a module is available in the current application.
/// </summary>
public enum ModuleStatus
{
    /// <summary>The module is not part of the application.</summary>
    Disabled,

    /// <summary>The module runs in the current process.</summary>
    Local,

    /// <summary>The module runs in another process and is reached through a client.</summary>
    Remote,
}

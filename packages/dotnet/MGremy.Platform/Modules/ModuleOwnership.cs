namespace MGremy.Platform.Modules;

/// <summary>
///     An entity and the only module allowed to read and write it. Every ownership declared by the active modules is
///     registered as a singleton.
/// </summary>
/// <param name="ModuleId">The identifier of the module.</param>
/// <param name="EntityType">The type of the entity.</param>
public sealed record ModuleOwnership(string ModuleId, Type EntityType);

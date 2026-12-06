using MGremy.Platform.Abstractions.Modules;

namespace MGremy.Platform.Modules;

internal sealed class ModuleState : IModuleState
{
    private readonly ModuleCatalog _catalog;
    private readonly IReadOnlyDictionary<string, ModuleStatus> _statuses;

    public IReadOnlyList<IModuleDefinition> ActiveModules { get; }

    public ModuleState(ModuleCatalog catalog, IReadOnlyDictionary<string, ModuleStatus> statuses)
    {
        _catalog = catalog;
        _statuses = statuses;
        ActiveModules = catalog.Modules.Where(x => IsActive(x.Id)).ToArray();
    }

    public ModuleStatus GetStatus(string id)
    {
        return _statuses.GetValueOrDefault(id, ModuleStatus.Disabled);
    }

    public bool IsActive(string id)
    {
        return GetStatus(id) is not ModuleStatus.Disabled;
    }

    public bool IsActive<T>()
    {
        return IsActive(_catalog.GetModuleId(typeof(T)));
    }
}

using MGremy.Platform.Abstractions.Modules;

namespace MGremy.Platform.Modules;

internal sealed class ModuleState : IModuleState
{
    private readonly IReadOnlyDictionary<string, ModuleStatus> _statuses;

    public IReadOnlyList<IModuleDefinition> ActiveModules { get; }

    public ModuleState(IReadOnlyList<IModuleDefinition> modules, IReadOnlyDictionary<string, ModuleStatus> statuses)
    {
        _statuses = statuses;
        ActiveModules = [.. modules.Where(x => IsActive(x.Id))];
    }

    public ModuleStatus GetStatus(string id)
    {
        return _statuses.GetValueOrDefault(id, ModuleStatus.Disabled);
    }

    public bool IsActive(string id)
    {
        return GetStatus(id) is not ModuleStatus.Disabled;
    }
}

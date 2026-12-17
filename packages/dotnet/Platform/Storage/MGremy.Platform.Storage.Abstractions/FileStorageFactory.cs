using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Storage.Abstractions;

internal sealed class FileStorageFactory : IFileStorageFactory
{
    private readonly IServiceProvider _services;
    private readonly string _moduleId;
    private readonly HashSet<string> _names;

    public FileStorageFactory(IServiceProvider services, string moduleId)
    {
        _services = services;
        _moduleId = moduleId;
        _names = [.. services.GetServices<StorageUse>().Where(x => x.ModuleId == moduleId).Select(x => x.Name)];
    }

    public IFileStorageService Create(string name = StorageConstants.DefaultName)
    {
        // Every storage a module uses is declared: the host refuses to start when one is not defined
        if (!_names.Contains(name))
            throw new InvalidOperationException(
                $"The module '{_moduleId}' does not use the storage '{name}': declare it with AddStorage(\"{name}\").");

        return _services.GetRequiredKeyedService<IFileStorageEngine>(name).Open(_moduleId);
    }
}

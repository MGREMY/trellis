using MGremy.Platform.Storage.Abstractions;

namespace MGremy.Platform.Storage.Local;

/// <summary>
///     One storage on the local disk: the files of a module are in its own sub-folder.
/// </summary>
internal sealed class LocalDiskEngine : IFileStorageEngine
{
    private readonly string _rootPath;

    public LocalDiskEngine(LocalDiskOption option)
    {
        _rootPath = Path.GetFullPath(option.Path);
    }

    public IFileStorageService Open(string moduleId)
    {
        return new LocalFileStorageService(Path.Combine(_rootPath, moduleId));
    }
}

namespace MGremy.Platform.Storage.Abstractions;

/// <summary>
///     Stores the files of one storage, such as the local disk or an S3 bucket. An engine package implements it and
///     registers it keyed by the name of the storage; the modules never use it.
/// </summary>
public interface IFileStorageEngine
{
    /// <summary>Opens the files of a module, which the other modules cannot reach.</summary>
    /// <param name="moduleId">The identifier of the module.</param>
    /// <returns>The files of the module.</returns>
    IFileStorageService Open(string moduleId);
}

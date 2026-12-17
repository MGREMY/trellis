namespace MGremy.Platform.Storage.Abstractions;

/// <summary>
///     Gives the storages a module uses, by name. A module injects it with its id as key:
///     <c>[FromKeyedServices(BlogsModule.Id)] IFileStorageFactory storages</c>.
/// </summary>
public interface IFileStorageFactory
{
    /// <summary>Creates the access of the module to one of its storages.</summary>
    /// <param name="name">The name of the storage, <see cref="StorageConstants.DefaultName" /> by default.</param>
    /// <returns>The files of the module in this storage.</returns>
    /// <exception cref="InvalidOperationException">The module did not declare this storage with <c>AddStorage</c>.</exception>
    IFileStorageService Create(string name = StorageConstants.DefaultName);
}

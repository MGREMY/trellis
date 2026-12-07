using MGremy.Platform.Abstractions.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MGremy.Platform.Storage;

/// <summary>
///     Registers the file storage on the local disk.
/// </summary>
public static class StorageServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers <see cref="IFileStorageService" /> on a folder of the local disk, created when the service is first
        ///     used. A file name that resolves outside the folder (absolute path, <c>..</c> segments) is refused with an
        ///     <see cref="ArgumentException" />, whatever the operation, and nothing is read, written or deleted.
        /// </summary>
        /// <param name="dataPath">The folder holding the files, absolute or relative to the working directory.</param>
        /// <returns>The service collection.</returns>
        public IServiceCollection AddLocalFileStorage(string dataPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(dataPath);

            services.TryAddSingleton<IFileStorageService>(_ => new LocalFileStorageService(dataPath));

            return services;
        }
    }
}

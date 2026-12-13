using MGremy.Platform.Storage.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Storage.Local.Extensions;

/// <summary>
///     Stores files on the local disk.
/// </summary>
public static class Extensions
{
    extension(IStorageBuilder storage)
    {
        /// <summary>
        ///     Stores the files of the storage being defined in a folder of the local disk, with a sub-folder per module.
        ///     The folder must be shared by every instance of the application, or the application must run once.
        /// </summary>
        /// <param name="configure">Gives the folder of the storage.</param>
        /// <returns>The storage builder.</returns>
        /// <example>
        ///     <code>
        /// services.AddStorage(s => s.UseLocalDisk(o => o.Path = "/data"));
        ///     </code>
        /// </example>
        public IStorageBuilder UseLocalDisk(Action<LocalDiskOption> configure)
        {
            var name = storage.Name;

            storage.Services.AddOptions<LocalDiskOption>(name)
                .Configure(configure)
                .Validate(o => !string.IsNullOrWhiteSpace(o.Path), $"LocalDiskOption.Path of the storage '{name}' must be set.")
                .ValidateOnStart();

            storage.Services.AddKeyedSingleton<IFileStorageEngine>(
                name,
                (sp, key) => new LocalDiskEngine(sp.GetRequiredService<IOptionsMonitor<LocalDiskOption>>().Get((string)key!)));

            return storage;
        }
    }
}

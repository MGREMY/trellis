using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Abstractions.Startup.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MGremy.Platform.Storage.Abstractions.Extensions;

/// <summary>
///     Declares the storages of a host and the storages its modules use.
/// </summary>
public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Defines the storages of the host: the default one, chosen on the builder itself, and named ones added with
        ///     <see cref="IStorageBuilder.Add" />. The modules declare the ones they use with <c>AddStorage</c>, before or
        ///     after this call.
        /// </summary>
        /// <param name="configure">Chooses the engine of each storage, such as <c>UseLocalDisk</c> or <c>UseS3</c>.</param>
        /// <returns>The service collection.</returns>
        /// <exception cref="InvalidOperationException">
        ///     The storages are already added, none is defined, a storage is defined twice, or a named storage has no
        ///     engine.
        /// </exception>
        /// <example>
        ///     <code>
        /// // One storage
        /// services.AddStorage(s => s.UseLocalDisk(o => o.Path = "/data"));
        ///
        /// // A default storage and a named one
        /// services.AddStorage(s => s
        ///     .UseS3(o => o.Bucket = "files")
        ///     .Add("temp", t => t.UseLocalDisk(o => o.Path = "/tmp/app")));
        ///     </code>
        /// </example>
        public IServiceCollection AddStorage(Action<IStorageBuilder> configure)
        {
            if (services.Any(x => x.ServiceType == typeof(IFileStorageEngine)))
                throw new InvalidOperationException("AddStorage must be called once, with every storage of the host.");

            var builder = new StorageBuilder(services, StorageConstants.DefaultName, []);
            configure(builder);

            var engines = services
                .Where(x => x.ServiceType == typeof(IFileStorageEngine) && x.IsKeyedService)
                .Select(x => (string)x.ServiceKey!)
                .ToList();

            if (engines is [])
                throw new InvalidOperationException(
                    "AddStorage needs a storage, for instance UseLocalDisk or UseS3.");

            if (engines.GroupBy(x => x).Where(x => x.Count() > 1).Select(x => x.Key).ToList() is [_, ..] twice)
                throw new InvalidOperationException(
                    $"The storages {string.Join(", ", twice.Select(x => $"'{x}'"))} are defined twice in AddStorage.");

            if (builder.Added.Except(engines).ToList() is [_, ..] empty)
                throw new InvalidOperationException(
                    $"The storages {string.Join(", ", empty.Select(x => $"'{x}'"))} have no engine: choose one, " +
                    "for instance UseLocalDisk or UseS3.");

            return services;
        }
    }

    extension(IModuleBuilder module)
    {
        /// <summary>
        ///     Declares a storage the module uses. Its files are kept apart from the ones of the other modules. The host
        ///     refuses to start when it does not define the storage (<c>AddStorage</c>).
        /// </summary>
        /// <remarks>
        ///     The module injects <see cref="IFileStorageFactory" /> with its id as key to reach any of its storages,
        ///     or <see cref="IFileStorageService" /> to reach the default one directly.
        /// </remarks>
        /// <param name="name">The name of the storage, <see cref="StorageConstants.DefaultName" /> by default.</param>
        /// <returns>The module builder.</returns>
        /// <example>
        ///     <code>
        /// // In the registration of the module
        /// blogs.AddStorage().AddStorage("temp");
        ///
        /// public BlogImport(
        ///     [FromKeyedServices(BlogsModule.Id)] IFileStorageService documents,
        ///     [FromKeyedServices(BlogsModule.Id)] IFileStorageFactory storages)
        ///     </code>
        /// </example>
        public IModuleBuilder AddStorage(string name = StorageConstants.DefaultName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            module.Services.TryAddKeyedSingleton<IFileStorageFactory>(
                module.ModuleId,
                (sp, key) => new FileStorageFactory(sp, (string)key!));

            if (name == StorageConstants.DefaultName)
                module.Services.TryAddKeyedSingleton<IFileStorageService>(
                    module.ModuleId,
                    (sp, key) => sp.GetRequiredKeyedService<IFileStorageFactory>(key).Create());

            module.Services.AddSingleton(new StorageUse(module.ModuleId, name));
            module.Services.AddStartupCheck<StorageCheck>();

            return module;
        }
    }
}

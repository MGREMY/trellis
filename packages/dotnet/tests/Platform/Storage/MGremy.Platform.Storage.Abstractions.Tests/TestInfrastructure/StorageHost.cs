using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules;
using MGremy.Platform.Modules.Extensions;
using MGremy.Platform.Storage.Abstractions;
using MGremy.Platform.Storage.Abstractions.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Storage.Abstractions.Tests.TestInfrastructure;

/// <summary>A host with the modules alpha and beta, both active, and the storages it is given.</summary>
public static class StorageHost
{
    public static IHost Build(Action<IStorageBuilder> storages, Action<ModuleDeclarations> modules)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Modules:Alpha:Enabled"] = "true",
            ["Modules:Beta:Enabled"] = "true"
        });
        builder.Services.AddStorage(storages);
        builder.AddModules(modules);

        return builder.Build();
    }

    extension(IStorageBuilder storage)
    {
        /// <summary>Gives the storage an engine keeping nothing, which tells the module it opens the storage for.</summary>
        public IStorageBuilder UseFake()
        {
            var name = storage.Name;
            storage.Services.AddKeyedSingleton<IFileStorageEngine>(name, new FakeEngine(name));

            return storage;
        }
    }

    private sealed class FakeEngine(string name) : IFileStorageEngine
    {
        public IFileStorageService Open(string moduleId) => new FakeFileStorageService(name, moduleId);
    }
}

/// <summary>A storage that keeps nothing: the tests only check which storage of which module they get.</summary>
public sealed record FakeFileStorageService(string Storage, string ModuleId) : IFileStorageService
{
    public Task<Stream> GetAsync(string fileName, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<string> SaveAsync(Stream stream, string? fileName = null, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<string> SaveAsync(byte[] bytes, string? fileName = null, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<bool> ExistsAsync(string fileName, CancellationToken ct = default) => throw new NotSupportedException();

    public Task DeleteAsync(string fileName, CancellationToken ct = default) => throw new NotSupportedException();
}

public sealed class AlphaDefinition : IModuleDefinition
{
    public const string ModuleId = "alpha";

    public string Id => ModuleId;
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

public sealed class BetaDefinition : IModuleDefinition
{
    public const string ModuleId = "beta";

    public string Id => ModuleId;
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

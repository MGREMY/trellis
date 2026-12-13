using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Storage.Abstractions;

internal sealed class StorageBuilder : IStorageBuilder
{
    // Shared by the builder of every storage: AddStorage checks them once everything is defined
    private readonly List<string> _added;

    public IServiceCollection Services { get; }

    public string Name { get; }

    /// <summary>Gets the names given to <see cref="Add" />, in order and with their duplicates.</summary>
    public IReadOnlyList<string> Added => _added;

    public StorageBuilder(IServiceCollection services, string name, List<string> added)
    {
        Services = services;
        Name = name;
        _added = added;
    }

    public IStorageBuilder Add(string name, Action<IStorageBuilder> configure)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        _added.Add(name);
        configure(new StorageBuilder(Services, name, _added));

        return this;
    }
}

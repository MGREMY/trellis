using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Storage.Abstractions;

/// <summary>
///     Defines the storages of a host. An engine package adds its own methods to it, such as <c>UseLocalDisk</c>, which
///     choose the engine of the storage named <see cref="Name" />.
/// </summary>
public interface IStorageBuilder
{
    /// <summary>Gets the service collection of the host.</summary>
    IServiceCollection Services { get; }

    /// <summary>Gets the name of the storage being defined: <see cref="StorageConstants.DefaultName" /> on <c>AddStorage</c>.</summary>
    string Name { get; }

    /// <summary>Defines another storage of the host.</summary>
    /// <param name="name">The name the modules give to <c>AddStorage</c> and <see cref="IFileStorageFactory.Create" />.</param>
    /// <param name="configure">Chooses the engine of the storage.</param>
    /// <returns>This builder.</returns>
    IStorageBuilder Add(string name, Action<IStorageBuilder> configure);
}

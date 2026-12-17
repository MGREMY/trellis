using MGremy.Platform.Abstractions.Startup;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Storage.Abstractions;

/// <summary>A storage a module declared with <c>AddStorage</c>.</summary>
internal sealed record StorageUse(string ModuleId, string Name);

/// <summary>
///     Refuses to start when a module uses a storage the host does not define. The modules register before or after
///     <c>AddStorage</c>, so only the finished registrations can tell.
/// </summary>
internal sealed class StorageCheck : IStartupCheck
{
    private readonly IServiceProviderIsKeyedService _services;
    private readonly IEnumerable<StorageUse> _uses;

    public StorageCheck(IServiceProviderIsKeyedService services, IEnumerable<StorageUse> uses)
    {
        _services = services;
        _uses = uses;
    }

    public Task<IReadOnlyList<string>> CheckAsync(CancellationToken ct)
    {
        IReadOnlyList<string> problems =
        [
            .. _uses
                .Where(x => !_services.IsKeyedService(typeof(IFileStorageEngine), x.Name))
                .GroupBy(x => x.Name)
                .Select(x => $"The modules {string.Join(", ", x.Select(use => $"'{use.ModuleId}'").Distinct())} " +
                             $"use the storage '{x.Key}', which the host does not define in AddStorage.")
        ];

        return Task.FromResult(problems);
    }
}

using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.TestModules.Samples;

public static class SamplesServiceCollectionExtensions
{
    public static IServiceCollection AddSamplesServices(this IServiceCollection services, IConfigurationSection section)
    {
        return services
            .AddModuleOwnership<SampleEntity>()
            .AddScoped<ISampleService, SampleService>();
    }
}

public sealed class SampleEntity
{
    public Guid Id { get; set; }
}

internal sealed class SampleService : ISampleService
{
    public Task<ServiceResponse<int>> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        return Task.FromResult<ServiceResponse<int>>(1);
    }
}

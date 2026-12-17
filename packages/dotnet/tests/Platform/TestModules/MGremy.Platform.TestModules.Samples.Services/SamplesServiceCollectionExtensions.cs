using MGremy.Platform.Abstractions.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.TestModules.Samples;

public static class SamplesServiceCollectionExtensions
{
    public static IServiceCollection AddSamplesServices(this IServiceCollection services, IConfigurationSection section)
    {
        return services.AddScoped<ISampleService, SampleService>();
    }
}

internal sealed class SampleService : ISampleService
{
    public Task<ServiceResponse<int>> ExecuteAsync(Guid query, CancellationToken ct = default)
    {
        return Task.FromResult<ServiceResponse<int>>(1);
    }
}

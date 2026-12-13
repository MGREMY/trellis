using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Caching.Abstractions;

internal sealed class CachingBuilder : ICachingBuilder
{
    public IServiceCollection Services { get; }

    public CachingBuilder(IServiceCollection services)
    {
        Services = services;
    }
}

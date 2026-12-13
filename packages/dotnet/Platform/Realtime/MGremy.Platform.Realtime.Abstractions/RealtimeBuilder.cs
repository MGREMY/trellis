using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Realtime.Abstractions;

internal sealed class RealtimeBuilder : IRealtimeBuilder
{
    public IServiceCollection Services { get; }

    public RealtimeBuilder(IServiceCollection services)
    {
        Services = services;
    }
}

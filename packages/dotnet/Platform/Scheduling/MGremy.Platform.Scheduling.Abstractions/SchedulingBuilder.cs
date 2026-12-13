using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Scheduling.Abstractions;

internal sealed class SchedulingBuilder : ISchedulingBuilder
{
    public IServiceCollection Services { get; }

    public SchedulingBuilder(IServiceCollection services)
    {
        Services = services;
    }
}

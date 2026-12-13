using MGremy.Platform.Messaging.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging;

internal sealed class MessagingBuilder : IMessagingBuilder
{
    public IServiceCollection Services { get; }

    /// <summary>Gets or sets whether the host receives messages, which needs a transport.</summary>
    public bool HasConsumers { get; set; }

    public MessagingBuilder(IServiceCollection services)
    {
        Services = services;
    }
}

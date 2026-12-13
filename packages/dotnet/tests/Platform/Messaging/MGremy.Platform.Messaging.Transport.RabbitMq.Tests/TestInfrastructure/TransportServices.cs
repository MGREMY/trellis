using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Abstractions.Transport;
using MGremy.Platform.Messaging.Transport.RabbitMq.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Transport.RabbitMq.Tests.TestInfrastructure;

/// <summary>The transport alone, as the engine resolves it: it is internal.</summary>
public sealed class TransportServices : IAsyncDisposable
{
    private readonly ServiceProvider _provider;

    public IMessageTransport Transport => _provider.GetRequiredService<IMessageTransport>();

    public TransportServices(string connectionString)
    {
        var services = new ServiceCollection();
        AddTo(services, connectionString);
        _provider = services.BuildServiceProvider();
    }

    /// <summary>Registers the transport only, without the engine of AddMessaging.</summary>
    public static void AddTo(IServiceCollection services, string connectionString)
    {
        new Builder(services).UseRabbitMq(o => o.ConnectionString = connectionString);
    }

    public static OutgoingMessage Message(
        string moduleId,
        string name,
        string body = """{"title":"Hello"}""",
        string initiatedBy = "anonymous",
        string? traceParent = null)
    {
        return new OutgoingMessage(Guid.NewGuid(), moduleId, name, body, initiatedBy, traceParent, DateTimeOffset.UtcNow);
    }

    public ValueTask DisposeAsync()
    {
        return _provider.DisposeAsync();
    }

    private sealed class Builder(IServiceCollection services) : IMessagingBuilder
    {
        public IServiceCollection Services => services;
    }
}

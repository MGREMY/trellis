namespace MGremy.Platform.Messaging.Transport.RabbitMq;

/// <summary>
///     How to reach RabbitMQ.
/// </summary>
public sealed class RabbitMqOption
{
    /// <summary>
    ///     Gets or sets the address of the broker, <c>amqp://</c> or <c>amqps://</c>, such as
    ///     <c>amqp://user:password@localhost:5672/</c>. Required.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;
}

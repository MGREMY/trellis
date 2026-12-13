using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Messaging.Abstractions.Transport;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Transport.RabbitMq.Extensions;

/// <summary>
///     Carries the messages through RabbitMQ.
/// </summary>
public static class Extensions
{
    extension(IMessagingBuilder messaging)
    {
        /// <summary>
        ///     Sends and receives the messages through RabbitMQ. The exchanges and the queues are created when first used.
        /// </summary>
        /// <remarks>
        ///     A message goes to the exchange of its module, with its name as routing key. A queue receives one message:
        ///     it is bound to the exchange of the module of the message, and dead-letters to its error queue
        ///     (<c>{queue}.errors</c>, on the <c>messaging.errors</c> exchange). A message sent before the queue exists,
        ///     because no Worker handling it ever started, is lost.
        /// </remarks>
        /// <param name="configure">Gives the address of the broker.</param>
        /// <returns>The messaging builder.</returns>
        /// <example>
        ///     <code>
        /// services.AddMessaging(m => m
        ///     .UseEntityFrameworkCore&lt;AppDbContext&gt;()
        ///     .UseRabbitMq(o => o.ConnectionString = configuration.GetConnectionString("rabbitmq")!));
        ///     </code>
        /// </example>
        public IMessagingBuilder UseRabbitMq(Action<RabbitMqOption> configure)
        {
            messaging.Services.AddOptions<RabbitMqOption>()
                .Configure(configure)
                .Validate(
                    // "localhost:5672" is an absolute address too, with "localhost" as its scheme
                    o => Uri.TryCreate(o.ConnectionString, UriKind.Absolute, out var uri) && uri.Scheme is "amqp" or "amqps",
                    "RabbitMqOption.ConnectionString must be an address such as amqp://user:password@localhost:5672/.")
                .ValidateOnStart();

            messaging.Services.AddSingleton<RabbitMqConnection>();
            messaging.Services.AddSingleton<IMessageTransport, RabbitMqTransport>();

            return messaging;
        }
    }
}

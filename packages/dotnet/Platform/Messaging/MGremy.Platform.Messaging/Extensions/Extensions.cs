using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Abstractions.Transport;
using MGremy.Platform.Messaging.Publishing;
using MGremy.Platform.Messaging.Receiving;
using MGremy.Platform.Messaging.Sending;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MGremy.Platform.Messaging.Extensions;

/// <summary>
///     Adds the messages between modules to a host.
/// </summary>
public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers <see cref="IMessageBus" />, with the storage of the messages and, for a Worker, their transport and
        ///     their handling. An API only publishes: it needs a storage, and never connects to the broker.
        /// </summary>
        /// <param name="configure">Chooses the storage, the transport, and whether the host receives messages.</param>
        /// <returns>The service collection.</returns>
        /// <exception cref="PlatformStartupException">
        ///     No storage was chosen, or the host receives messages without a transport.
        /// </exception>
        /// <exception cref="InvalidOperationException">The messaging was already added to the host.</exception>
        /// <example>
        ///     <code>
        /// // API
        /// services.AddMessaging(m => m.UseEntityFrameworkCore&lt;AppDbContext&gt;());
        ///
        /// // Worker
        /// services.AddMessaging(m => m
        ///     .UseEntityFrameworkCore&lt;AppDbContext&gt;()
        ///     .UseRabbitMq(o => o.ConnectionString = rabbitMq)
        ///     .AddConsumers());
        ///     </code>
        /// </example>
        public IServiceCollection AddMessaging(Action<IMessagingBuilder> configure)
        {
            if (services.Any(x => x.ServiceType == typeof(IMessageBus)))
                throw new InvalidOperationException("AddMessaging must be called once.");

            var builder = new MessagingBuilder(services);
            configure(builder);

            var hasStorage = services.Any(x => x.ServiceType == typeof(IOutboxStore));
            var hasTransport = services.Any(x => x.ServiceType == typeof(IMessageTransport));

            PlatformStartupException.ThrowIfNotEmpty([
                .. hasStorage ? [] : new[] { "The messaging has no storage: choose one, such as UseEntityFrameworkCore." },
                .. !builder.HasConsumers || hasTransport
                    ? []
                    : new[] { "The messaging receives messages without a transport: choose one, such as UseRabbitMq." },
            ]);

            services.TryAddSingleton(TimeProvider.System);
            services.AddScoped<IMessageBus, MessageBus>();

            return services;
        }
    }

    extension(IMessagingBuilder messaging)
    {
        /// <summary>
        ///     Makes the host a Worker: it sends the messages of the outbox, and handles the messages of the active modules
        ///     from their queues. Several Workers can share the same database and broker, with the same active modules.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         A handler runs in a transaction of the DbContext of the storage, saved and committed after it with the
        ///         inbox and the messages it publishes. It uses the DbContext it is given, may save many times or use
        ///         savepoints, but must not begin a transaction of its own.
        ///     </para>
        ///     <para>
        ///         A failed message is tried again from the start, <see cref="MessagingOption.Retries" /> times, then moved to
        ///         the error queue: what the handler did outside the database, such as an email, is done again. The messages
        ///         are handled in no guaranteed order.
        ///     </para>
        /// </remarks>
        /// <param name="configure">Changes the retries, the sending of the outbox and the retention of the inbox.</param>
        /// <returns>The messaging builder.</returns>
        public IMessagingBuilder AddConsumers(Action<MessagingOption>? configure = null)
        {
            // AddMessaging creates every builder: it checks a transport is chosen when the host receives messages
            ((MessagingBuilder)messaging).HasConsumers = true;

            messaging.Services.AddOptions<MessagingOption>()
                .Configure(o => configure?.Invoke(o))
                .Validate(o => o.Retries >= 0, "MessagingOption.Retries must be 0 or more.")
                .Validate(o => o.BatchSize >= 1, "MessagingOption.BatchSize must be 1 or more.")
                .Validate(o => o.RetryDelay >= TimeSpan.Zero, "MessagingOption.RetryDelay must not be negative.")
                .Validate(o => o.SendInterval > TimeSpan.Zero, "MessagingOption.SendInterval must be positive.")
                .Validate(o => o.ClaimDuration > TimeSpan.Zero, "MessagingOption.ClaimDuration must be positive.")
                .Validate(o => o.InboxRetention > TimeSpan.Zero, "MessagingOption.InboxRetention must be positive.")
                .ValidateOnStart();

            messaging.Services.AddSingleton<MessageProcessor>();
            // The receiver first: the hosted services start in this order, and the transport creates the queues when it
            // subscribes. A message sent before its queue exists would be lost
            messaging.Services.AddHostedService<MessageReceiver>();
            messaging.Services.AddHostedService<OutboxSender>();
            messaging.Services.AddHostedService<InboxCleaner>();

            return messaging;
        }
    }
}

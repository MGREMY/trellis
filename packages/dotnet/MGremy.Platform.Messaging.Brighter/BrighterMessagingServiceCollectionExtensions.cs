using System.Data.Common;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Messaging.Brighter.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Paramore.Brighter;
using Paramore.Brighter.Extensions.DependencyInjection;
using Paramore.Brighter.MessagingGateway.RMQ.Async;
using Paramore.Brighter.Observability;
using Paramore.Brighter.Outbox.Hosting;
using Paramore.Brighter.PostgreSql;
using Paramore.Brighter.ServiceActivator.Extensions.DependencyInjection;
using Paramore.Brighter.ServiceActivator.Extensions.Hosting;

namespace MGremy.Platform.Messaging.Brighter;

/// <summary>
///     Registers the messages between modules on Brighter. A host calls one of these methods, once.
/// </summary>
public static class BrighterMessagingServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers <see cref="IMessageBus" /> for a host that only publishes, such as an API. The messages are saved
        ///     with the data by <c>SaveChangesAsync</c>, even when they are the only change, and a Worker sends them: this
        ///     host never connects to the broker.
        /// </summary>
        /// <remarks>
        ///     The tables of the <c>messaging</c> schema must exist: the application's migration runs the
        ///     <c>messaging-postgresql.sql</c> script shipped with the package. Startup fails with a
        ///     <see cref="PlatformStartupException" /> when they are missing, or when <typeparamref name="TDbContext" /> uses
        ///     a retrying execution strategy (<c>EnableRetryOnFailure</c>). Call this method after registering the DbContext:
        ///     its interceptors can then publish messages too.
        /// </remarks>
        /// <typeparam name="TDbContext">The DbContext whose save sends the messages, on PostgreSQL.</typeparam>
        /// <returns>The service collection.</returns>
        /// <exception cref="InvalidOperationException">The messaging was already added to the host.</exception>
        public IServiceCollection AddMessageBus<TDbContext>()
            where TDbContext : DbContext
        {
            if (services.Any(x => x.ServiceType == typeof(IMessageBus)))
                throw new InvalidOperationException("The messaging must be added once to a host: a Worker can publish too.");

            services.AddSingleton<DepositInterceptor<TDbContext>>();
            services.ConfigureDbContext<TDbContext>((sp, options) =>
                options.AddInterceptors(sp.GetRequiredService<DepositInterceptor<TDbContext>>()));
            services.AddScoped<IMessageBus, MessageBus<TDbContext>>();
            services.AddHostedService<MessagingStartupCheck<TDbContext>>();

            return services;
        }

        /// <summary>
        ///     Registers everything a Worker needs: <see cref="IMessageBus" />, the sending of the saved messages to
        ///     RabbitMQ, and the handlers declared by the active modules. Several Workers can share the same database and
        ///     broker, with the same active modules.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         A handler runs in a transaction of <typeparamref name="TDbContext" />, which is saved and committed after
        ///         it: it must not open its own. A message that fails is tried again 3 times, then moved to the
        ///         <c>{queue}.errors</c> queue. The messages are handled in no guaranteed order.
        ///     </para>
        ///     <para>
        ///         At startup, the queues that no active module uses any more are deleted when they are empty. The others are
        ///         kept, receive nothing new, and the <c>messaging</c> health check is <c>Degraded</c>.
        ///     </para>
        ///     <para>The requirements are those of <c>AddMessageBus</c>, which this method includes.</para>
        /// </remarks>
        /// <typeparam name="TDbContext">The DbContext of the handlers, whose save sends the messages, on PostgreSQL.</typeparam>
        /// <param name="databaseConnectionString">The connection string of the database of <typeparamref name="TDbContext" />.</param>
        /// <param name="rabbitMqConnectionString">The AMQP address of RabbitMQ, such as <c>amqp://user:password@host:5672</c>.</param>
        /// <returns>The service collection.</returns>
        /// <exception cref="InvalidOperationException">The messaging was already added to the host.</exception>
        public IServiceCollection AddBrighterMessaging<TDbContext>(string databaseConnectionString, string rabbitMqConnectionString)
            where TDbContext : DbContext
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(databaseConnectionString);
            ArgumentException.ThrowIfNullOrWhiteSpace(rabbitMqConnectionString);

            services.AddMessageBus<TDbContext>();

            services.AddSingleton(new WorkerConnections(databaseConnectionString, rabbitMqConnectionString));
            services.AddSingleton<QueueReconciler>();
            services.AddHostedService(sp => sp.GetRequiredService<QueueReconciler>());
            services.AddHealthChecks().AddCheck<QueueReconciler>("messaging");

            return AddWorker<TDbContext>(
                services,
                databaseConnectionString,
                _ => exchange => new RabbitMqProducer(new RmqMessageProducer(
                    Connection(rabbitMqConnectionString, exchange),
                    new RmqPublication { Topic = new RoutingKey(exchange), MakeChannels = OnMissingChannel.Create })),
                _ => handler => new RmqSubscription(
                    new SubscriptionName(handler.QueueName),
                    new ChannelName(handler.QueueName),
                    new RoutingKey(handler.MessageName),
                    typeof(InboundMessage),
                    noOfPerformers: handler.Parallelism,
                    messagePumpType: MessagePumpType.Proactor,
                    channelFactory: new RabbitMqChannelFactory(
                        new ChannelFactory(new RmqMessageConsumerFactory(Connection(rabbitMqConnectionString, handler.PublisherId)))),
                    deadLetterChannelName: new ChannelName(MessagingSetup.ErrorQueue(handler.QueueName)),
                    deadLetterRoutingKey: new RoutingKey(MessagingSetup.ErrorQueue(handler.QueueName)),
                    emptyChannelDelay: TimeSpan.FromMilliseconds(50),
                    // Not quorum queues: the broker cannot delete one on the condition that it is empty
                    queueType: QueueType.Classic));
        }

        /// <summary>
        ///     Registers the same as <c>AddBrighterMessaging</c> without a broker, for the tests of an application: the
        ///     messages go through the same outbox, inbox, retries and handlers, but the queues are in memory. Those not
        ///     handled when the host stops are lost.
        /// </summary>
        /// <typeparam name="TDbContext">The DbContext of the handlers, whose save sends the messages, on PostgreSQL.</typeparam>
        /// <param name="databaseConnectionString">The connection string of the database of <typeparamref name="TDbContext" />.</param>
        /// <returns>The service collection.</returns>
        /// <exception cref="InvalidOperationException">The messaging was already added to the host.</exception>
        public IServiceCollection AddInMemoryMessaging<TDbContext>(string databaseConnectionString)
            where TDbContext : DbContext
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(databaseConnectionString);

            services.AddMessageBus<TDbContext>();
            services.AddSingleton(new InternalBus());

            return AddWorker<TDbContext>(
                services,
                databaseConnectionString,
                sp => exchange => new InMemoryProducer(
                    exchange, sp.GetRequiredService<InternalBus>(), sp.GetServices<MessageHandlerRegistration>()),
                sp => handler => new InMemorySubscription(
                    new SubscriptionName(handler.QueueName),
                    new ChannelName(handler.QueueName),
                    new RoutingKey(handler.QueueName),
                    typeof(InboundMessage),
                    noOfPerformers: handler.Parallelism,
                    messagePumpType: MessagePumpType.Proactor,
                    channelFactory: new InMemoryChannelFactory(sp.GetRequiredService<InternalBus>(), TimeProvider.System),
                    emptyChannelDelay: TimeSpan.FromMilliseconds(10))
                {
                    DeadLetterRoutingKey = new RoutingKey(MessagingSetup.ErrorQueue(handler.QueueName)),
                });
        }
    }

    // The order of the hosted services matters: the queues exist before the first message is sent, or it would be lost
    private static IServiceCollection AddWorker<TDbContext>(
        IServiceCollection services,
        string databaseConnectionString,
        Func<IServiceProvider, Func<string, IAmAMessageProducerAsync>> producers,
        Func<IServiceProvider, Func<MessageHandlerRegistration, Subscription>> subscriptions)
        where TDbContext : DbContext
    {
        var outbox = new MessagingOutbox(databaseConnectionString);

        services.AddSingleton<IAmABrighterTracer, OriginTracer>();
        services.AddSingleton<MessageProcessor<TDbContext>>();
        services.AddSingleton<IAmARelationalDatabaseConfiguration>(outbox.DatabaseConfiguration);
        // At Information, Brighter writes every sweep and the content of every message
        services.AddLogging(x => x.AddFilter("Paramore.Brighter", LogLevel.Warning));

        var brighter = services
            .AddConsumers(sp => new ConsumersOptions
            {
                Subscriptions = sp.GetServices<MessageHandlerRegistration>().Select(subscriptions(sp)).ToArray(),
                HandlerLifetime = ServiceLifetime.Scoped,
            })
            .AsyncHandlers(x => x.RegisterAsync<InboundMessage, InboundMessageHandler<TDbContext>>())
            .MapperRegistry(x => x.RegisterAsync<InboundMessage, InboundMessageMapper>())
            .AddProducers(
                sp => new ProducersConfiguration
                {
                    ProducerRegistry = new Worker.ProducerRegistry(producers(sp)),
                    Outbox = outbox,
                    // Never used, Brighter only reads its type: the bus writes to the outbox in the transaction of EF Core
                    TransactionProvider = typeof(PostgreSqlTransactionProvider),
                    DistributedLock = new SweeperLock(databaseConnectionString),
                },
                ServiceLifetime.Singleton);

        services.AddHostedService<ServiceActivatorHostedService>();
        services.AddHostedService(sp => new InboxCleaner(databaseConnectionString, sp.GetRequiredService<ILogger<InboxCleaner>>()));
        brighter
            .UseOutboxSweeper(x =>
            {
                x.TimerInterval = 1;
                x.MinimumMessageAge = TimeSpan.Zero;
                x.BatchSize = 500;
            })
            .UseOutboxArchiver<DbTransaction>(new NullOutboxArchiveProvider(), x =>
            {
                x.MinimumAge = TimeSpan.FromHours(1);
                x.ArchiveBatchSize = 1000;
            });

        return services;
    }

    // Brighter shares one TCP connection between the same addresses
    private static RmqMessagingGatewayConnection Connection(string address, string exchange)
    {
        return new RmqMessagingGatewayConnection
        {
            AmpqUri = new AmqpUriSpecification(new Uri(address), circuitBreakTimeInMilliseconds: 5000),
            Exchange = new Exchange(exchange, durable: true),
            DeadLetterExchange = new Exchange(MessagingSetup.ErrorExchange, durable: true),
            PersistMessages = true,
        };
    }
}

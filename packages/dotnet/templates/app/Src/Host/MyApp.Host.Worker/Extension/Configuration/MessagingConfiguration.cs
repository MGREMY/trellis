using MGremy.Platform.Messaging.Extensions;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;
using MGremy.Platform.Messaging.Transport.RabbitMq;
using MGremy.Platform.Messaging.Transport.RabbitMq.Extensions;
using Microsoft.Extensions.Options;
using MyApp.Domain.Models;

namespace MyApp.Host.Worker.Extension.Configuration;

public static class MessagingConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Register the messages between the modules: the Worker sends the ones of the outbox to RabbitMQ, and runs
        ///     the handlers of the modules.
        /// </summary>
        public TBuilder AddAppMessaging()
        {
            builder.Services
                .AddOptions<RabbitMqOption>()
                .Configure<IOptions<WorkerOption>>((options, workerOptions) =>
                {
                    options.ConnectionString = workerOptions.Value.MessageBroker.ConnectionString;
                });

            // The connection string is set above, from the configuration of the Worker
            builder.Services.AddMessaging(messaging => messaging
                .UseEntityFrameworkCore<AppDbContext>()
                .UseRabbitMq(_ => { })
                .AddConsumers());

            return builder;
        }
    }
}

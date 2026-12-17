using MGremy.Platform.Messaging.Extensions;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;
using MyApp.Domain.Models;

namespace MyApp.Host.Api.Extension.Configuration;

public static class MessagingConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Register the messages between the modules. The API only saves them in the outbox: the Worker sends and
        ///     handles them, so the API never connects to the broker.
        /// </summary>
        public TBuilder AddAppMessaging()
        {
            builder.Services.AddMessaging(messaging => messaging.UseEntityFrameworkCore<AppDbContext>());

            return builder;
        }
    }
}

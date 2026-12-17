using MGremy.Platform.Messaging;
using OpenTelemetry.Trace;

namespace MyApp.Host.Worker.Extension.Configuration;

public static class TelemetryConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Add the handling of the messages to the traces of the service defaults. It follows the trace of the request
        ///     that published the message.
        /// </summary>
        public TBuilder AddAppTelemetry()
        {
            builder.Services
                .AddOpenTelemetry()
                .WithTracing(options => options.AddSource(MessagingTelemetryConstants.ActivitySourceName));

            return builder;
        }
    }
}

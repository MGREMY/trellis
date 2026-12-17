using Microsoft.Extensions.Hosting;
using ServiceDefaults.Extension;

namespace ServiceDefaults;

public static class Extensions
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Add OpenTelemetry, self Health Check and Serilog to the application.
        ///     An HTTP host calls <c>AddHttpServiceDefaults</c> instead.
        /// </summary>
        public TBuilder AddServiceDefaults()
        {
            builder
                .ConfigureOpenTelemetry()
                .ConfigureHealthCheck()
                .ConfigureLog();

            return builder;
        }
    }
}

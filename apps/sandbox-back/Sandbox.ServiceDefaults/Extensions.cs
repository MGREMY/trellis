using Microsoft.Extensions.Hosting;
using Sandbox.ServiceDefaults.Extension;

namespace Sandbox.ServiceDefaults;

public static class Extensions
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Add OpenTelemetry, self Health Check and Serilog to the application
        /// </summary>
        /// <typeparam name="TBuilder">
        ///     <see cref="IHostApplicationBuilder" />
        /// </typeparam>
        /// <returns>
        ///     <see cref="IHostApplicationBuilder" />
        /// </returns>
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

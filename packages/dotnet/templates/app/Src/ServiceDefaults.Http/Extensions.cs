using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace ServiceDefaults.Http;

public static class Extensions
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Add the service defaults and the ASP.NET Core instrumentation.
        ///     The requests of the health endpoints are left out of the traces.
        /// </summary>
        public TBuilder AddHttpServiceDefaults()
        {
            builder.AddServiceDefaults();

            builder.Services
                .AddOpenTelemetry()
                .WithMetrics(options => options.AddAspNetCoreInstrumentation())
                .WithTracing(options => options.AddAspNetCoreInstrumentation(instrumentation =>
                {
                    instrumentation.Filter = context =>
                        !context.Request.Path.StartsWithSegments(ServiceDefaultConstant.AliveEndpointPath)
                        && !context.Request.Path.StartsWithSegments(ServiceDefaultConstant.HealthEndpointPath);
                }));

            return builder;
        }
    }

    extension(WebApplication application)
    {
        /// <summary>
        ///     Map the Health and Alive endpoints
        /// </summary>
        public WebApplication MapDefaultEndpoint()
        {
            // Mapped in every environment so orchestrators (Docker, Kubernetes...) can probe the host
            application.MapHealthChecks(ServiceDefaultConstant.HealthEndpointPath, new HealthCheckOptions
            {
                ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
            });

            // Liveness only runs the checks tagged "live" (the "self" check), not the dependencies
            application.MapHealthChecks(ServiceDefaultConstant.AliveEndpointPath, new HealthCheckOptions
            {
                Predicate = r => r.Tags.Contains(ServiceDefaultConstant.LiveTag)
            });

            return application;
        }
    }
}

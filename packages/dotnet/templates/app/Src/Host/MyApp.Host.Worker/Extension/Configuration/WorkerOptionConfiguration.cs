using Microsoft.Extensions.Options;

namespace MyApp.Host.Worker.Extension.Configuration;

public static class WorkerOptionConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Bind <see cref="WorkerOption" /> to the <see cref="WorkerOption.SectionKey" /> section, validated by
        ///     <see cref="WorkerOptionValidator" /> at startup (and on first read). Every configuration that needs a
        ///     setting reads it through <see cref="IOptions{TOptions}" />: call this first.
        /// </summary>
        public TBuilder AddAppOptions()
        {
            builder.Services.AddSingleton<IValidateOptions<WorkerOption>, WorkerOptionValidator>();
            builder.Services
                .AddOptions<WorkerOption>()
                .BindConfiguration(WorkerOption.SectionKey)
                .ValidateOnStart();

            return builder;
        }
    }

    extension(IServiceProvider serviceProvider)
    {
        /// <summary>
        ///     The validated <see cref="WorkerOption" />, for the registrations that take a factory instead of options.
        /// </summary>
        public WorkerOption GetAppOption()
        {
            return serviceProvider.GetRequiredService<IOptions<WorkerOption>>().Value;
        }
    }
}

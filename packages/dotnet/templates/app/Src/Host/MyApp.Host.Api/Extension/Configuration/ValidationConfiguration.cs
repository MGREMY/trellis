using FluentValidation;
using MyApp.Host.Api.Contracts.Requests;

namespace MyApp.Host.Api.Extension.Configuration;

public static class ValidationConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Register the validators of the requests shared by the modules. The ones of a module are next to its
        ///     endpoints, where they are found without registration.
        /// </summary>
        public TBuilder AddAppValidation()
        {
            builder.Services
                .AddSingleton<IValidator<PaginationApiRequest>, PaginationApiRequest.Validator>()
                .AddSingleton<IValidator<SearchApiRequest>, SearchApiRequest.Validator>();

            return builder;
        }
    }
}

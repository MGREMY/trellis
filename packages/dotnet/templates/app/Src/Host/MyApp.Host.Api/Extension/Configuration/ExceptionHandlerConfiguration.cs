using MGremy.Platform.AspNetCore.EntityFrameworkCore.Extensions;

namespace MyApp.Host.Api.Extension.Configuration;

public static class ExceptionHandlerConfiguration
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Register the exceptions that are not a 500. The middleware running them is added by <c>UseModules</c>.
        /// </summary>
        public TBuilder AddAppExceptionHandlers()
        {
            builder.Services
                .AddExceptionHandler<PaginationExceptionHandler>()
                .AddConcurrencyConflictHandler();

            return builder;
        }
    }
}

using FluentValidation;
using MGremy.Pagination;
using MGremy.Platform.Abstractions.Errors;
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Errors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Sandbox.Common.Http;

public static class PaginationServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Validates the paginated requests, and answers 400 to those naming a property or a value that does not fit.
        /// </summary>
        public IServiceCollection AddPagination()
        {
            return services
                .AddSingleton<IValidator<PaginationApiRequest>, PaginationApiRequest.Validator>()
                .AddExceptionHandler<InvalidPaginationExceptionHandler>();
        }
    }

    private sealed class InvalidPaginationExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            if (exception is not InvalidPaginationRequestException) return false;

            await ServiceErrorResponse.Invalid(PlatformErrors.InvalidPaginationRequest).ToProblem().ExecuteAsync(httpContext);

            return true;
        }
    }
}

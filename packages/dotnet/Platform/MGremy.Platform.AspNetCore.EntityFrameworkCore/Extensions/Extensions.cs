using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.AspNetCore.EntityFrameworkCore.Extensions;

/// <summary>
///     Turns the Entity Framework Core errors into problem details.
/// </summary>
public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Answers 409 with the code <c>concurrency_conflict</c> when a <c>DbUpdateConcurrencyException</c> goes through
        ///     a service, instead of a 500. Any other exception is left to the other handlers.
        /// </summary>
        /// <returns>The service collection.</returns>
        /// <example>
        ///     <code>
        /// builder.Services.AddConcurrencyConflictHandler();
        ///     </code>
        /// </example>
        public IServiceCollection AddConcurrencyConflictHandler()
        {
            return services.AddExceptionHandler<ConcurrencyExceptionHandler>();
        }
    }
}

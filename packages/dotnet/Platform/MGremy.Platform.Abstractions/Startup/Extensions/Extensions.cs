using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MGremy.Platform.Abstractions.Startup.Extensions;

/// <summary>
///     Declares the checks run before the application starts.
/// </summary>
public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds a check run before the application starts. Adding the same check twice runs it once, so a check
        ///     shared by several modules can be added by each of them.
        /// </summary>
        /// <typeparam name="TCheck">The check.</typeparam>
        /// <returns>The service collection.</returns>
        /// <example>
        ///     <code>
        /// // In the registration of the module
        /// roles.Services.AddStartupCheck&lt;DefaultRolesCheck>();
        ///     </code>
        /// </example>
        public IServiceCollection AddStartupCheck<TCheck>()
            where TCheck : class, IStartupCheck
        {
            services.TryAddEnumerable(ServiceDescriptor.Scoped<IStartupCheck, TCheck>());
            return services;
        }
    }
}

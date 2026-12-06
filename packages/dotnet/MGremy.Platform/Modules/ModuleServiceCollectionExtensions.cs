using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Modules;

/// <summary>
///     What a module declares while its services are registered.
/// </summary>
public static class ModuleServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Declares that the module being registered owns an entity. The application does not start when two modules
        ///     own the same one.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity.</typeparam>
        /// <returns>The service collection.</returns>
        /// <exception cref="InvalidOperationException">No module is being registered.</exception>
        public IServiceCollection AddModuleOwnership<TEntity>()
            where TEntity : class
        {
            return services.AddSingleton(
                new ModuleOwnership(ModuleRegistration.GetCurrentModuleId(services), typeof(TEntity)));
        }
    }
}

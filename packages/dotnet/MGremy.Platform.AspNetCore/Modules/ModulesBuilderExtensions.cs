using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.AspNetCore.Modules;

/// <summary>
///     Declares modules with their endpoints.
/// </summary>
public static class ModulesBuilderExtensions
{
    extension(ModulesBuilder modules)
    {
        /// <summary>Declares a module that is always active, with its endpoints.</summary>
        /// <typeparam name="TDefinition">The definition of the module.</typeparam>
        /// <param name="services">Registers the services of the module, given its configuration section.</param>
        /// <param name="endpoints">Maps the endpoints of the module, below <c>/{id}</c>.</param>
        /// <returns>The modules builder.</returns>
        public ModulesBuilder Core<TDefinition>(
            Action<IServiceCollection, IConfigurationSection> services,
            Action<ModuleEndpointRouteBuilder> endpoints)
            where TDefinition : class, IModuleDefinition, new()
        {
            return modules.Core<TDefinition>(WithEndpoints<TDefinition>(services, endpoints));
        }

        /// <summary>
        ///     Declares a module running in this process when <c>Enabled</c> is <c>true</c> in its configuration section,
        ///     with its endpoints.
        /// </summary>
        /// <typeparam name="TDefinition">The definition of the module.</typeparam>
        /// <param name="services">Registers the services of the module, given its configuration section.</param>
        /// <param name="endpoints">Maps the endpoints of the module, below <c>/{id}</c>.</param>
        /// <returns>The modules builder.</returns>
        public ModulesBuilder Module<TDefinition>(
            Action<IServiceCollection, IConfigurationSection> services,
            Action<ModuleEndpointRouteBuilder> endpoints)
            where TDefinition : class, IModuleDefinition, new()
        {
            return modules.Module<TDefinition>(WithEndpoints<TDefinition>(services, endpoints));
        }
    }

    // Part of the services of the module: they are registered only when it is active, and so are its endpoints
    private static Action<IServiceCollection, IConfigurationSection> WithEndpoints<TDefinition>(
        Action<IServiceCollection, IConfigurationSection> addServices,
        Action<ModuleEndpointRouteBuilder> endpoints)
        where TDefinition : class, IModuleDefinition, new()
    {
        return (services, section) =>
        {
            var id = new TDefinition().Id;

            addServices(services, section);
            services.AddSingleton(new ModuleEndpoints(id, endpoints));
            services.AddOpenApi(id, options => options.ShouldInclude = x => x.GroupName == id);
        };
    }
}

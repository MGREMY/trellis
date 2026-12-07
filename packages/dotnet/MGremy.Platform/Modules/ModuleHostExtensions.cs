using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Actors;
using MGremy.Platform.Data;
using MGremy.Platform.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Modules;

/// <summary>
///     Composes the modules in a host.
/// </summary>
public static class ModuleHostExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        ///     Declares the modules of the host and registers the active ones. A module gets its own configuration
        ///     section only, <c>Modules:BlogPosts</c> for <c>blog-posts</c>; nothing of a disabled module is run or loaded.
        /// </summary>
        /// <remarks>
        ///     In every environment, the host also refuses to start when a service cannot be built, or when a
        ///     <c>DbContext</c> has pending migrations.
        /// </remarks>
        /// <param name="configure">Declares the modules, in any order.</param>
        /// <returns>The host builder.</returns>
        /// <exception cref="PlatformStartupException">
        ///     The modules or their configuration are not consistent. The exception lists every problem.
        /// </exception>
        /// <exception cref="InvalidOperationException">The modules were already added to the host.</exception>
        /// <example>
        ///     <code>
        /// builder.AddModules(m => m
        ///     .Core&lt;UsersModuleDefinition>((s, cfg) => s.AddUsersServices(cfg))
        ///     .Module&lt;BlogsModuleDefinition>((s, cfg) => s.AddBlogsServices(cfg), c => c.AddBlogsConsumers()));
        ///     </code>
        /// </example>
        public IHostApplicationBuilder AddModules(Action<ModulesBuilder> configure)
        {
            var services = builder.Services;

            if (services.Any(x => x.ServiceType == typeof(ModuleCatalog)))
                throw new InvalidOperationException("AddModules must be called once, with every module of the host.");

            var modules = new ModulesBuilder();
            configure(modules);
            var declarations = modules.Declarations;

            var statuses = new Dictionary<string, ModuleStatus>();
            ThrowIfAny([
                .. ModuleChecks.CheckDefinitions(declarations),
                .. ModuleChecks.ReadStatuses(declarations, builder.Configuration, statuses),
                .. ModuleChecks.CheckRequires(declarations, statuses)
            ]);

            var catalog = new ModuleCatalog(declarations.Select(x => x.Definition).ToArray());
            var registration = new ModuleRegistration();

            services.AddSingleton(catalog);
            services.AddSingleton(registration);
            services.AddSingleton<IModuleState>(new ModuleState(catalog, statuses));
            services.AddTransient(typeof(IOptionalService<>), typeof(OptionalService<>));
            // For a host without HTTP: the ASP.NET Core package registers the actor of the request after this one
            services.AddScoped<ActorContext>();
            services.AddScoped<ICurrentActor>(sp => sp.GetRequiredService<ActorContext>());
            services.AddHostedService(sp => new PendingMigrationsCheck(sp.GetRequiredService<IServiceScopeFactory>(), services));

            var problems = new List<string>();
            foreach (var (definition, _, addServices, addConsumers) in declarations)
            {
                if (statuses[definition.Id] is ModuleStatus.Disabled) continue;

                var section = builder.Configuration.GetSection(ModuleNames.ConfigurationSection(definition.Id));

                registration.ModuleId = definition.Id;
                addServices(services, section);
                var consumers = new ConsumersBuilder(services, definition.Id, section, catalog);
                addConsumers?.Invoke(consumers);
                problems.AddRange(consumers.Problems);
                registration.ModuleId = null;
            }

            ThrowIfAny([.. problems, .. ModuleChecks.CheckRegistrations(services)]);

            // The default only validates in Development: a missing service must not wait for its first use in production
            builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true
            }));

            return builder;
        }
    }

    private static void ThrowIfAny(string[] problems)
    {
        if (problems is not []) throw new PlatformStartupException(problems);
    }
}

using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Startup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Modules.Extensions;

/// <summary>
///     Composes the modules in a host.
/// </summary>
public static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        ///     Declares the modules of the host and registers the active ones, with what every host needs: the state of the
        ///     modules, the optional services, the actor of the current scope and the startup checks. A module gets its
        ///     own configuration section only, <c>Modules:BlogPosts</c> for <c>blog-posts</c>; nothing of a disabled
        ///     module is run or loaded.
        /// </summary>
        /// <param name="configure">Declares the modules, in any order.</param>
        /// <returns>The host builder.</returns>
        /// <exception cref="PlatformStartupException">
        ///     The modules or their configuration are not consistent. The exception lists every problem.
        /// </exception>
        /// <exception cref="InvalidOperationException">The modules were already added to the host.</exception>
        /// <example>
        ///     <code>
        /// builder.AddModules(m => m
        ///     .Core&lt;UsersModuleDefinition>(users => users.AddUsers())
        ///     .Module&lt;BlogsModuleDefinition>(blogs => blogs.AddBlogs())
        ///     .Remote&lt;BillingModuleDefinition>(services => services.AddBillingClient()));
        ///     </code>
        /// </example>
        public IHostApplicationBuilder AddModules(Action<ModuleDeclarations> configure)
        {
            if (builder.Services.Any(x => x.ServiceType == typeof(IModuleState)))
                throw new InvalidOperationException("AddModules must be called once, with every module of the host.");

            var declarations = new ModuleDeclarations();
            configure(declarations);

            var statuses = ModuleChecks.ReadStatuses(declarations.All, builder.Configuration);

            builder.Services.AddSingleton<IModuleState>(
              new ModuleState([.. declarations.All.Select(x => x.Definition)], statuses));
            builder.Services.AddTransient<IOptionalService, OptionalService>();
            // For a host without HTTP: the ASP.NET Core package registers the actor of the request after this one. One
            // instance per scope under both types: the code starting an action sets the actor that ICurrentActor reads
            builder.Services.AddScoped<ActorContext>();
            builder.Services.AddScoped<ICurrentActor>(sp => sp.GetRequiredService<ActorContext>());
            // Before any hosted service of the modules: the checks the modules and the packages add run first
            builder.Services.AddHostedService<StartupChecks>();

            var problems = new List<string>();
            foreach (var (definition, _, register) in declarations.All)
            {
                if (statuses[definition.Id] is ModuleStatus.Disabled) continue;

                var module = new ModuleBuilder(
                  definition.Id,
                  builder.Services,
                  builder.Configuration.GetSection(ModuleDeclaration.ConfigurationSection(definition.Id)));

                register(module);
                problems.AddRange(module.Problems);
            }

            PlatformStartupException.ThrowIfNotEmpty(problems);

            return builder;
        }
    }
}

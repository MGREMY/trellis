using Asp.Versioning;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.AspNetCore.Actors;
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Errors;
using MGremy.Platform.AspNetCore.Validation;
using MGremy.Platform.Modules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.AspNetCore.Modules.Extensions;

/// <summary>
///     Composes the modules in an API.
/// </summary>
public static class Extensions
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>
        ///     Declares the modules of the API and registers the active ones, with what their endpoints share: permissions,
        ///     validation, problem details, API versions and one OpenAPI document by version (<c>v1</c>). The
        ///     application registers its authentication and its <see cref="ICurrentUser" />, and calls <c>UseModules</c>.
        /// </summary>
        /// <param name="configure">Declares the modules, in any order.</param>
        /// <returns>The application builder.</returns>
        /// <exception cref="PlatformStartupException">
        ///     The modules or their configuration are not consistent. The exception lists every problem.
        /// </exception>
        /// <exception cref="InvalidOperationException">The modules were already added to the host.</exception>
        /// <example>
        ///     <code>
        /// builder.AddModules(m => m
        ///     .Core&lt;UsersModuleDefinition>(users => users.AddUsers(), e => e.MapUsers())
        ///     .Module&lt;BlogsModuleDefinition>(blogs => blogs.AddBlogs(), e => e.MapBlogs(withPosts: e.IsActive(PostsModule.Id))));
        ///     </code>
        /// </example>
        public WebApplicationBuilder AddModules(Action<ModuleDeclarations> configure)
        {
            MGremy.Platform.Modules.Extensions.Extensions.AddModules(builder, configure);

            var services = builder.Services;

            services.AddSingleton<ModuleEndpointSources>();
            services.AddSingleton<EndpointValidators>();

            services.AddAuthentication();
            services.AddAuthorization();
            services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
            services.AddScoped<ICurrentActor, HttpCurrentActor>();
            services.AddHostedService<EndpointPermissionsCheck>();

            services
                .AddApiVersioning(options =>
                {
                    options.ApiVersionReader = ApiVersionReader.Combine(
                        new HeaderApiVersionReader("X-Api-Version"),
                        new QueryStringApiVersionReader("api-version"));
                    options.DefaultApiVersion = new ApiVersion(1.0);
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.ReportApiVersions = true;
                })
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                })
                .AddOpenApi();

            services.AddProblemDetails();
            // After the default writer: only used for the requests it declines (Accept without JSON)
            services.AddSingleton<IProblemDetailsWriter, JsonProblemDetailsWriter>();

            return builder;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        ///     Handles errors, authenticates and authorizes the requests, then maps the endpoints of the active modules and
        ///     <c>GET /modules</c>, which gives their ids to any authenticated user. A middleware that must run before the
        ///     authentication, such as the forwarded headers, is added before this call.
        /// </summary>
        /// <returns>The application.</returns>
        public WebApplication UseModules()
        {
            // One call for all of them because their order matters: the status code pages only give a body to the 401 and
            // 403 of the middlewares that follow them
            app.UseExceptionHandler(new ExceptionHandlerOptions
            {
                // A malformed request throws in Development only, where it would become a 500
                StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
                    ? badRequest.StatusCode
                    : StatusCodes.Status500InternalServerError
            });
            app.UseStatusCodePages();
            app.UseAuthentication();
            app.UseAuthorization();

            var modules = app.Services.GetRequiredService<IModuleState>();

            app.MapGet("/modules", () => modules.ActiveModules.Select(x => x.Id)).RequireAuthorization();

            foreach (var (id, map) in app.Services.GetServices<ModuleEndpoints>())
            {
                var group = app.NewVersionedApi(id)
                    .MapGroup($"/{id}")
                    .WithTags(id)
                    .RequireAuthorization()
                    .AddEndpointFilterFactory(ValidationFilter.Create);

                map(new ModuleEndpointRouteBuilder(group, modules));
            }

            app.Services.GetRequiredService<ModuleEndpointSources>().DataSources =
                ((IEndpointRouteBuilder)app).DataSources;

            return app;
        }
    }

    extension(ModuleDeclarations declarations)
    {
        /// <summary>Declares a module that is always active, with its endpoints.</summary>
        /// <typeparam name="TDefinition">The definition of the module.</typeparam>
        /// <param name="register">Registers the module: its services, and what the platform packages add to it.</param>
        /// <param name="endpoints">Maps the endpoints of the module, below <c>/{id}</c>.</param>
        /// <returns>The module declarations.</returns>
        public ModuleDeclarations Core<TDefinition>(
            Action<IModuleBuilder> register,
            Action<ModuleEndpointRouteBuilder> endpoints)
            where TDefinition : class, IModuleDefinition, new()
        {
            return declarations.Core<TDefinition>(WithEndpoints(register, endpoints));
        }

        /// <summary>
        ///     Declares a module running in this process when <c>Enabled</c> is <c>true</c> in its configuration section,
        ///     with its endpoints.
        /// </summary>
        /// <typeparam name="TDefinition">The definition of the module.</typeparam>
        /// <param name="register">Registers the module: its services, and what the platform packages add to it.</param>
        /// <param name="endpoints">Maps the endpoints of the module, below <c>/{id}</c>.</param>
        /// <returns>The module declarations.</returns>
        public ModuleDeclarations Module<TDefinition>(
            Action<IModuleBuilder> register,
            Action<ModuleEndpointRouteBuilder> endpoints)
            where TDefinition : class, IModuleDefinition, new()
        {
            return declarations.Module<TDefinition>(WithEndpoints(register, endpoints));
        }
    }

    // Part of the services of the module: they are registered only when it is active, and so are its endpoints
    private static Action<IModuleBuilder> WithEndpoints(
        Action<IModuleBuilder> register,
        Action<ModuleEndpointRouteBuilder> endpoints)
    {
        return module =>
        {
            var id = module.ModuleId;

            register(module);
            module.Services.AddSingleton(new ModuleEndpoints(id, endpoints));
        };
    }
}

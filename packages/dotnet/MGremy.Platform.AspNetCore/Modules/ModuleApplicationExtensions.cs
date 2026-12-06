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

namespace MGremy.Platform.AspNetCore.Modules;

/// <summary>
///     Composes the modules in an API.
/// </summary>
public static class ModuleApplicationExtensions
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>
        ///     Declares the modules of the API and registers the active ones, with what their endpoints share: permissions,
        ///     validation, problem details, API versions and one OpenAPI document by module, named after its id. The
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
        ///     .Core&lt;UsersModuleDefinition>((s, cfg) => s.AddUsersServices(cfg), e => e.MapUsersEndpoints())
        ///     .Module&lt;BlogsModuleDefinition>((s, cfg) => s.AddBlogsServices(cfg),
        ///         e => e.MapBlogsEndpoints(withPosts: e.IsActive(PostsModule.Id))));
        ///     </code>
        /// </example>
        public WebApplicationBuilder AddModules(Action<ModulesBuilder> configure)
        {
            ModuleHostExtensions.AddModules(builder, configure);

            var services = builder.Services;

            services.AddSingleton<ModuleEndpointSources>();
            services.AddSingleton<EndpointValidators>();

            services.AddAuthentication();
            services.AddAuthorization();
            services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
            services.AddScoped<ICurrentActor, HttpCurrentActor>();
            services.AddHostedService<EndpointPermissionsCheck>();

            services.AddApiVersioning(options =>
            {
                options.ApiVersionReader = ApiVersionReader.Combine(
                    new HeaderApiVersionReader("X-Api-Version"),
                    new QueryStringApiVersionReader("api-version"));
                options.DefaultApiVersion = new ApiVersion(1.0);
                options.AssumeDefaultVersionWhenUnspecified = true;
                options.ReportApiVersions = true;
            });

            services.AddProblemDetails();
            services.AddExceptionHandler<ConcurrencyExceptionHandler>();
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
                    .WithGroupName(id)
                    .RequireAuthorization()
                    .AddEndpointFilterFactory(ValidationFilter.Create);

                map(new ModuleEndpointRouteBuilder(group, modules));
            }

            app.Services.GetRequiredService<ModuleEndpointSources>().DataSources = ((IEndpointRouteBuilder)app).DataSources;

            return app;
        }
    }
}

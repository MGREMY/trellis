using System.Net;
using System.Text.Json;
using MGremy.Platform.Abstractions;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.EntityFrameworkCore.Extensions;
using MGremy.Platform.AspNetCore.Modules.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MGremy.Platform.AspNetCore.EntityFrameworkCore.Tests;

public sealed partial class ConcurrencyExceptionHandlerTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Get_ConcurrencyExceptionLeftByAService_Returns409WithItsCode()
        {
            await using var app = await StartAsync();

            using var response = await app.GetTestClient().GetAsync("/alpha/concurrency", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct)).RootElement;
            problem.GetProperty("code").GetString().ShouldBe(PlatformConstants.Errors.ConcurrencyConflict);
        }

        [Fact]
        public async Task Get_OtherException_IsLeftToTheOtherHandlers()
        {
            await using var app = await StartAsync();

            using var response = await app.GetTestClient().GetAsync("/alpha/unexpected", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        }

        private static async Task<WebApplication> StartAsync()
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
            builder.WebHost.UseTestServer();
            builder.Logging.ClearProviders();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Modules:Alpha:Enabled"] = "true" });
            builder.Services.AddAuthentication();
            // Registered by the application, read by the authorization of every request
            builder.Services.AddScoped<ICurrentUser, AnonymousUser>();
            builder.Services.AddConcurrencyConflictHandler();
            builder.AddModules(m => m.Module<AlphaDefinition>(
                _ => { },
                e =>
                {
                    e.MapGet("/concurrency", IResult () => throw new DbUpdateConcurrencyException("row changed"))
                        .AllowAnonymous().HasApiVersion(1.0);
                    e.MapGet("/unexpected", IResult () => throw new InvalidOperationException("failure"))
                        .AllowAnonymous().HasApiVersion(1.0);
                }));

            var app = builder.Build();
            app.UseModules();
            await app.StartAsync(Ct);

            return app;
        }

        private sealed class AlphaDefinition : IModuleDefinition
        {
            public string Id => "alpha";
            public IReadOnlyList<string> Requires => [];
            public IReadOnlyList<string> Optional => [];
            public IReadOnlyList<string> Permissions => [];
        }

        private sealed class AnonymousUser : ICurrentUser
        {
            public Task<Guid?> GetIdAsync(CancellationToken ct = default) => Task.FromResult<Guid?>(null);

            public Task<IReadOnlySet<string>> GetPermissionsAsync(CancellationToken ct = default) =>
                Task.FromResult<IReadOnlySet<string>>(new HashSet<string>());
        }
    }
}

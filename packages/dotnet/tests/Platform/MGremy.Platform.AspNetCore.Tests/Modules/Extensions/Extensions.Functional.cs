using System.Net;
using System.Text.Json;
using MGremy.Platform.AspNetCore.Tests.TestInfrastructure;
using MGremy.Platform.Modules;
using Microsoft.AspNetCore.Builder;

namespace MGremy.Platform.AspNetCore.Tests.Modules.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Get_RouteOfAnActiveModule_IsPrefixedByItsId()
        {
            await using var api = await StartAlphaAsync();

            using var prefixed = await api.Client.GetAsUserAsync("/alpha/ping");
            using var unprefixed = await api.Client.GetAsUserAsync("/ping");

            prefixed.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await prefixed.Content.ReadAsStringAsync(Ct)).ShouldBe("pong");
            unprefixed.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Get_ModuleEndpointWithoutAuthentication_Returns401()
        {
            await using var api = await StartAlphaAsync();

            using var response = await api.Client.GetAsync("/alpha/ping", Ct);

            await response.ReadProblemAsync(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Get_ModuleEndpointAllowingAnonymous_Returns200()
        {
            await using var api = await StartAlphaAsync();

            using var response = await api.Client.GetAsync("/alpha/public", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Get_EndpointOfADisabledModule_Returns404()
        {
            await using var api = await StartAsync(
                m => m
                    .Module<AlphaDefinition>(_ => { }, e => e.MapAlphaEndpoints())
                    .Module<BetaDefinition>(_ => { }, e => e.MapGet("/ping", () => "beta").HasApiVersion(1.0)),
                TestApi.Enabled("alpha"));

            using var alpha = await api.Client.GetAsUserAsync("/alpha/ping");
            using var beta = await api.Client.GetAsUserAsync("/beta/ping");

            alpha.StatusCode.ShouldBe(HttpStatusCode.OK);
            beta.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task AddModules_DisabledModule_NeverMapsItsEndpoints()
        {
            var mapped = false;

            await using var api = await StartAsync(m => m.Module<AlphaDefinition>(
                _ => { },
                _ => mapped = true));

            mapped.ShouldBeFalse();
        }

        [Fact]
        public async Task Get_CoreModuleDisabledByConfiguration_StillServesItsEndpoints()
        {
            await using var api = await StartAsync(
                m => m.Core<AlphaDefinition>(_ => { }, e => e.MapAlphaEndpoints()),
                new Dictionary<string, string?> { ["Modules:Alpha:Enabled"] = "false" });

            using var response = await api.Client.GetAsUserAsync("/alpha/ping");

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Get_EndpointDependingOnAnotherModule_ExistsOnlyWithIt()
        {
            await using var without = await StartAlphaAsync();
            await using var with = await StartAsync(
                m => m
                    .Module<AlphaDefinition>(_ => { }, e => e.MapAlphaEndpoints())
                    .Module<BetaDefinition>(_ => { }, e => e.MapGet("/ping", () => "beta").HasApiVersion(1.0)),
                TestApi.Enabled("alpha", "beta"));

            using var absent = await without.Client.GetAsUserAsync("/alpha/beta-only");
            using var present = await with.Client.GetAsUserAsync("/alpha/beta-only");

            absent.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            present.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Get_Modules_WithoutAuthentication_Returns401()
        {
            await using var api = await StartAlphaAsync();

            using var response = await api.Client.GetAsync("/modules", Ct);

            await response.ReadProblemAsync(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Get_Modules_Authenticated_ListsTheActiveModulesOnly()
        {
            await using var api = await StartAsync(
                m => m
                    .Module<AlphaDefinition>(_ => { }, e => e.MapAlphaEndpoints())
                    .Module<BetaDefinition>(_ => { }, e => e.MapGet("/ping", () => "beta").HasApiVersion(1.0)),
                TestApi.Enabled("alpha"));

            using var response = await api.Client.SendAsync(api.Client.Request(HttpMethod.Get, "/modules"), Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadFromJsonAsync<string[]>(Ct)).ShouldBe(["alpha"]);
        }

        [Fact]
        public async Task Get_Modules_AuthenticatedUserWithoutAnyPermission_Returns200()
        {
            await using var api = await StartAlphaAsync();

            using var response = await api.Client.SendAsync(api.Client.Request(HttpMethod.Get, "/modules", userId: Guid.NewGuid(), permissions: []), Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Get_VersionedEndpointWithoutVersion_ServesTheDefaultVersion()
        {
            await using var api = await StartAlphaAsync();

            using var response = await api.Client.GetAsUserAsync("/alpha/versioned");

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("v1");
        }

        [Fact]
        public async Task Get_VersionedEndpointWithVersionInTheHeader_ServesThatVersion()
        {
            await using var api = await StartAlphaAsync();
            using var request = api.Client.Request(HttpMethod.Get, "/alpha/versioned");
            request.Headers.Add("X-Api-Version", "2.0");

            using var response = await api.Client.SendAsync(request, Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("v2");
        }

        [Fact]
        public async Task Get_VersionedEndpointWithVersionInTheQuery_ServesThatVersion()
        {
            await using var api = await StartAlphaAsync();
            using var request = api.Client.Request(HttpMethod.Get, "/alpha/versioned?api-version=2.0");

            using var response = await api.Client.SendAsync(request, Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("v2");
        }

        [Fact]
        public async Task Get_VersionedEndpointWithAnUnsupportedVersion_Returns400Problem()
        {
            await using var api = await StartAlphaAsync();
            using var request = api.Client.Request(HttpMethod.Get, "/alpha/versioned");
            request.Headers.Add("X-Api-Version", "3.0");

            using var response = await api.Client.SendAsync(request, Ct);

            var problem = await response.ReadProblemAsync(HttpStatusCode.BadRequest);
            problem.GetProperty("code").GetString().ShouldBe("UnsupportedApiVersion");
        }

        [Fact]
        public async Task Get_VersionedEndpoint_ReportsTheSupportedVersions()
        {
            await using var api = await StartAlphaAsync();

            using var response = await api.Client.GetAsUserAsync("/alpha/versioned");

            response.Headers.GetValues("api-supported-versions").ShouldBe(["1.0, 2.0"]);
        }

        [Fact]
        public async Task GetOpenApi_ActiveModules_HaveOneDocumentEachWithTheirOwnRoutes()
        {
            await using var api = await StartAsync(
                m => m
                    .Module<AlphaDefinition>(_ => { }, e => e.MapAlphaEndpoints())
                    .Module<BetaDefinition>(_ => { }, e => e.MapGet("/things", () => "beta").HasApiVersion(1.0)),
                TestApi.Enabled("alpha", "beta"),
                configureApp: app => app.MapOpenApi());

            var alpha = await ReadPathsAsync(api, "alpha");
            var beta = await ReadPathsAsync(api, "beta");

            alpha.ShouldContain("/alpha/ping");
            alpha.ShouldNotContain(x => x.StartsWith("/beta"));
            beta.ShouldBe(["/beta/things"]);
        }

        [Fact]
        public async Task GetOpenApi_DisabledModule_HasNoDocument()
        {
            await using var api = await StartAsync(
                m => m
                    .Module<AlphaDefinition>(_ => { }, e => e.MapAlphaEndpoints())
                    .Module<BetaDefinition>(_ => { }, e => e.MapGet("/things", () => "beta").HasApiVersion(1.0)),
                TestApi.Enabled("alpha"),
                configureApp: app => app.MapOpenApi());

            using var alpha = await api.Client.GetAsync("/openapi/alpha.json", Ct);
            using var beta = await api.Client.GetAsync("/openapi/beta.json", Ct);

            alpha.StatusCode.ShouldBe(HttpStatusCode.OK);
            beta.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Get_UnknownRoute_Returns404Problem()
        {
            await using var api = await StartAlphaAsync();

            using var response = await api.Client.GetAsUserAsync("/unknown");

            (await response.ReadProblemAsync(HttpStatusCode.NotFound)).GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
        }

        [Theory]
        [InlineData("Production")]
        [InlineData("Development")]
        public async Task Post_MalformedBody_Returns400(string environment)
        {
            await using var api = await StartAsync(
                m => m.Module<AlphaDefinition>(_ => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"),
                environment);
            using var request = api.Client.Request(HttpMethod.Post, "/alpha/free");
            request.Content = new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json");

            using var response = await api.Client.SendAsync(request, Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        [Theory]
        [InlineData("Production")]
        [InlineData("Development")]
        public async Task Get_UnexpectedException_Returns500WithoutDetails(string environment)
        {
            await using var api = await StartAsync(
                m => m.Module<AlphaDefinition>(_ => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"),
                environment);

            using var response = await api.Client.GetAsUserAsync("/alpha/errors/unexpected");

            var problem = await response.ReadProblemAsync(HttpStatusCode.InternalServerError);
            problem.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
            var body = problem.GetRawText();
            body.ShouldNotContain(AlphaEndpoints.UnexpectedDetail);
            body.ShouldNotContain(nameof(InvalidOperationException));
            problem.TryGetProperty("detail", out _).ShouldBeFalse();
        }

        private static async Task<string[]> ReadPathsAsync(TestApi api, string document)
        {
            using var response = await api.Client.GetAsync($"/openapi/{document}.json", Ct);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            return JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct)).RootElement
                .GetProperty("paths").EnumerateObject().Select(x => x.Name).ToArray();
        }

        private static Task<TestApi> StartAlphaAsync()
        {
            return StartAsync(m => m.Module<AlphaDefinition>(_ => { }, e => e.MapAlphaEndpoints()), TestApi.Enabled("alpha"));
        }

        private static Task<TestApi> StartAsync(
            Action<ModuleDeclarations> modules,
            IReadOnlyDictionary<string, string?>? settings = null,
            string environment = "Production",
            Action<WebApplication>? configureApp = null)
        {
            return TestApi.StartAsync(modules, settings, environment, configureApp: configureApp);
        }
    }
}

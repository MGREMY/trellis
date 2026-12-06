using System.Net;
using MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

namespace MGremy.Platform.AspNetCore.Tests.Authorization;

public sealed partial class PermissionEndpointExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task RequirePermission_Anonymous_Returns401()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.GetAsync("/alpha/read", Ct);

            await response.ReadProblemAsync(HttpStatusCode.Unauthorized);
            api.UserCalls.GetPermissionsCalls.ShouldBe(0);
        }

        [Fact]
        public async Task RequirePermission_UserWithThePermission_Returns200()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.GetAsUserAsync("/alpha/read", [AlphaDefinition.Read]);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        [Fact]
        public async Task RequirePermission_UserWithAnotherPermission_Returns403()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.GetAsUserAsync("/alpha/read", [AlphaDefinition.Write]);

            await response.ReadProblemAsync(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task RequirePermission_UserWithoutPermission_Returns403()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.GetAsUserAsync("/alpha/read", []);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task RequirePermission_UserWithTheWildcard_Returns200()
        {
            await using var api = await StartAsync();

            using var read = await api.Client.GetAsUserAsync("/alpha/read", ["*"]);
            using var write = await api.Client.SendAsync(
                api.Client.Request(HttpMethod.Put, "/alpha/write", Guid.NewGuid(), ["*"]), Ct);

            read.StatusCode.ShouldBe(HttpStatusCode.OK);
            write.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        [Fact]
        public async Task RequirePermission_AuthenticatedCallerUnknownToTheApplication_Returns403EvenWithThePermission()
        {
            await using var api = await StartAsync();
            using var request = api.Client.Request(HttpMethod.Get, "/alpha/read", userId: null, permissions: [AlphaDefinition.Read]);

            using var response = await api.Client.SendAsync(request, Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            api.UserCalls.GetPermissionsCalls.ShouldBe(0);
        }

        [Fact]
        public async Task RequirePermission_PermissionOfADifferentEndpoint_IsCheckedPerEndpoint()
        {
            await using var api = await StartAsync();
            using var request = api.Client.Request(HttpMethod.Put, "/alpha/write", Guid.NewGuid(), [AlphaDefinition.Read]);

            using var response = await api.Client.SendAsync(request, Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Get_EndpointWithoutPermission_OnlyNeedsAnAuthenticatedUser()
        {
            await using var api = await StartAsync();

            using var anonymous = await api.Client.GetAsync("/alpha/ping", Ct);
            using var authenticated = await api.Client.GetAsUserAsync("/alpha/ping", []);

            anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            authenticated.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        private static Task<TestApi> StartAsync()
        {
            return TestApi.StartAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"));
        }
    }
}

using System.Net;
using System.Text.Json;
using Sandbox.Roles.Contracts;
using Sandbox.Modules.Tests.TestInfrastructure;
using Sandbox.Tests.Shared.Containers;

namespace Sandbox.Modules.Tests.Modules;

public sealed partial class RolesModuleTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional(ContainersFixture containers, SharedApp shared)
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Permission_OfAnIncludedRole_IsGivenAndRemovedAtOnce()
        {
            var (app, admin) = await shared.GetAsync(containers);
            var user = await app.SignInAsync(Ct);
            var reader = await CreateRoleAsync(admin);
            var editor = await CreateRoleAsync(admin);
            await admin.Client.SetAsync($"/roles/{reader}/permissions/blogs:read", true, Ct).ShouldBeAsync(HttpStatusCode.NoContent);
            await admin.Client.SetAsync($"/roles/{editor}/inclusions/{reader}", true, Ct).ShouldBeAsync(HttpStatusCode.NoContent);

            await admin.Client.SetAsync($"/roles/{editor}/users/{user.Id}", true, Ct).ShouldBeAsync(HttpStatusCode.NoContent);
            (await user.Client.GetPermissionsAsync(Ct)).ShouldBe(["blogs:read"]);
            await user.Client.QueryAsync("/blogs", new { }, Ct).ShouldBeAsync(HttpStatusCode.OK);

            // The permissions of the user are cached by now
            await admin.Client.SetAsync($"/roles/{reader}/permissions/blogs:read", false, Ct).ShouldBeAsync(HttpStatusCode.NoContent);
            (await user.Client.GetPermissionsAsync(Ct)).ShouldBeEmpty();
            await user.Client.QueryAsync("/blogs", new { }, Ct).ShouldBeAsync(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Inclusion_MakingACycle_IsRefused()
        {
            var (_, admin) = await shared.GetAsync(containers);
            var first = await CreateRoleAsync(admin);
            var second = await CreateRoleAsync(admin);
            await admin.Client.SetAsync($"/roles/{first}/inclusions/{second}", true, Ct).ShouldBeAsync(HttpStatusCode.NoContent);

            await admin.Client.SetAsync($"/roles/{second}/inclusions/{first}", true, Ct)
                .ShouldBeAsync(HttpStatusCode.Conflict, RolesErrors.InclusionCycle);
            await admin.Client.SetAsync($"/roles/{first}/inclusions/{first}", true, Ct)
                .ShouldBeAsync(HttpStatusCode.Conflict, RolesErrors.InclusionCycle);
        }

        [Fact]
        public async Task Permission_ThatNoModuleDefines_IsRefused()
        {
            var (_, admin) = await shared.GetAsync(containers);
            var role = await CreateRoleAsync(admin);

            await admin.Client.SetAsync($"/roles/{role}/permissions/blogs:unknown", true, Ct)
                .ShouldBeAsync(HttpStatusCode.NotFound, RolesErrors.UnknownPermission);
            await admin.Client.SetAsync($"/roles/{role}/permissions/*", true, Ct)
                .ShouldBeAsync(HttpStatusCode.NotFound, RolesErrors.UnknownPermission);
        }

        [Fact]
        public async Task SystemRole_IsNeverChanged()
        {
            var (_, admin) = await shared.GetAsync(containers);
            var superadmin = await GetSuperadminAsync(admin);

            await admin.Client.DeleteAsync($"/roles/{superadmin}", Ct).ShouldBeAsync(HttpStatusCode.Conflict, RolesErrors.SystemRole);
            await admin.Client.SetAsync($"/roles/{superadmin}/permissions/blogs:read", false, Ct)
                .ShouldBeAsync(HttpStatusCode.Conflict, RolesErrors.SystemRole);
        }

        [Fact]
        public async Task LastTwoSuperadmins_RemovedAtTheSameTime_KeepOne()
        {
            await using var app = await SandboxApp.StartAsync(containers);
            var first = await app.SignInAsync(Ct);
            await Eventually.ShouldAsync(async () => (await first.Client.GetPermissionsAsync(Ct)).ShouldNotBeEmpty());
            var second = await app.SignInAsync(Ct);
            var superadmin = await GetSuperadminAsync(first);
            await first.Client.SetAsync($"/roles/{superadmin}/users/{second.Id}", true, Ct).ShouldBeAsync(HttpStatusCode.NoContent);

            var answers = await Task.WhenAll(
                first.Client.SetAsync($"/roles/{superadmin}/users/{first.Id}", false, Ct),
                second.Client.SetAsync($"/roles/{superadmin}/users/{second.Id}", false, Ct));

            answers.Select(x => x.StatusCode).ShouldBe([HttpStatusCode.NoContent, HttpStatusCode.Conflict], ignoreOrder: true);
        }

        private static Task<Guid> CreateRoleAsync(TestUser admin)
        {
            return admin.Client.CreateAsync("/roles", new { name = $"role-{Guid.NewGuid():N}" }, Ct);
        }

        private static async Task<Guid> GetSuperadminAsync(TestUser admin)
        {
            var roles = await admin.Client.GetJsonAsync($"/roles/users/{admin.Id}", Ct);

            return roles.EnumerateArray().Single().GetProperty("id").GetGuid();
        }
    }
}

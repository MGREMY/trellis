using System.Net;
using System.Net.Http.Json;
using Sandbox.Users.Contracts;
using Sandbox.Modules.Tests.TestInfrastructure;
using Sandbox.Tests.Shared.Containers;

namespace Sandbox.Modules.Tests.Modules;

public sealed partial class UsersModuleTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional(ContainersFixture containers, SharedApp shared)
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Sync_FirstUser_BecomesSuperadmin_AndNotTheSecond()
        {
            await using var app = await SandboxApp.StartAsync(containers);

            var first = await app.SignInAsync(Ct);
            await Eventually.ShouldAsync(async () =>
                (await first.Client.GetPermissionsAsync(Ct)).ShouldBe(
                    ["users:read", "users:write", "roles:read", "roles:write", "blogs:read", "blogs:write", "posts:read", "posts:write"],
                    ignoreOrder: true));
            var second = await app.SignInAsync(Ct);

            // Once another message of the second user is handled, theirs is too
            await first.Client.CreateAsync("/blogs", new { name = "After" }, Ct);
            await Eventually.ShouldAsync(async () =>
                (await first.Client.GetJsonAsync("/notifications", Ct)).GetArrayLength().ShouldBe(1));
            (await second.Client.GetPermissionsAsync(Ct)).ShouldBeEmpty();
        }

        [Fact]
        public async Task Sync_SameUserAtTheSameTime_CreatesThemOnce()
        {
            var (app, _) = await shared.GetAsync(containers);
            var client = app.CreateClient($"user-{Guid.NewGuid():N}");

            var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => client.PostAsync("/users/sync", null, Ct)));

            answers.ShouldAllBe(x => x.StatusCode == HttpStatusCode.NoContent);
        }

        [Fact]
        public async Task Sync_UserKnownAsMissing_IsFoundRightAfter()
        {
            var (app, _) = await shared.GetAsync(containers);
            var client = app.CreateClient($"user-{Guid.NewGuid():N}");
            await client.GetAsync("/users/me", Ct).ShouldBeAsync(HttpStatusCode.NotFound, UsersErrors.NotFound);

            await client.PostAsync("/users/sync", null, Ct).ShouldBeAsync(HttpStatusCode.NoContent);

            await client.GetAsync("/users/me", Ct).ShouldBeAsync(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Delete_User_LosesAccessAndCannotSignInAgain()
        {
            var (app, admin) = await shared.GetAsync(containers);
            var user = await app.SignInAsync(Ct);

            await admin.Client.DeleteAsync($"/users/{user.Id}", Ct).ShouldBeAsync(HttpStatusCode.NoContent);

            await user.Client.GetAsync("/users/me", Ct).ShouldBeAsync(HttpStatusCode.NotFound, UsersErrors.NotFound);
            await user.Client.PostAsync("/users/sync", null, Ct).ShouldBeAsync(HttpStatusCode.Forbidden, UsersErrors.Deleted);
        }

        [Fact]
        public async Task Delete_LastSuperadmin_IsRefused()
        {
            var (_, admin) = await shared.GetAsync(containers);

            await admin.Client.DeleteAsync($"/users/{admin.Id}", Ct)
                .ShouldBeAsync(HttpStatusCode.Conflict, UsersErrors.LastSuperadmin);
        }

        [Fact]
        public async Task Update_OldVersion_IsRefused()
        {
            var (app, admin) = await shared.GetAsync(containers);
            var user = await app.SignInAsync(Ct);
            var version = (await admin.Client.GetJsonAsync($"/users/{user.Id}", Ct)).GetProperty("version").GetUInt32();
            var update = new { userName = "renamed", email = "renamed@sandbox.test", version };

            await admin.Client.PutAsJsonAsync($"/users/{user.Id}", update, Ct).ShouldBeAsync(HttpStatusCode.OK);

            await admin.Client.PutAsJsonAsync($"/users/{user.Id}", update, Ct).ShouldBeAsync(HttpStatusCode.Conflict);
        }
    }
}

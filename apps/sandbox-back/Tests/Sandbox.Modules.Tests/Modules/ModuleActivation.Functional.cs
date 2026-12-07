using System.Net;
using MGremy.Platform;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain;
using Sandbox.Modules.Tests.TestInfrastructure;
using Sandbox.Tests.Shared.Containers;

namespace Sandbox.Modules.Tests.Modules;

public sealed partial class ModuleActivationTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional(ContainersFixture containers, SharedApp shared)
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task PostsDisabled_BlogsWorkWithoutThem()
        {
            await using var app = await SandboxApp.StartAsync(containers, ("Modules:Posts:Enabled", "false"));
            var admin = await app.SignInAsync(Ct);
            await Eventually.ShouldAsync(async () =>
                (await admin.Client.GetPermissionsAsync(Ct)).ShouldBe(
                    ["users:read", "users:write", "roles:read", "roles:write", "blogs:read", "blogs:write"], ignoreOrder: true));

            var blogId = await admin.Client.CreateAsync("/blogs", new { name = "Alone" }, Ct);

            (await admin.Client.GetJsonAsync($"/blogs/{blogId}", Ct)).TryGetProperty("postCount", out _).ShouldBeFalse();
            await admin.Client.GetAsync($"/blogs/{blogId}/posts", Ct).ShouldBeAsync(HttpStatusCode.NotFound);
            await admin.Client.GetAsync($"/posts?blogId={blogId}", Ct).ShouldBeAsync(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task EveryOptionalModuleDisabled_Starts()
        {
            await using var app = await SandboxApp.StartAsync(
                containers, ("Modules:Blogs:Enabled", "false"), ("Modules:Posts:Enabled", "false"));
            var user = await app.SignInAsync(Ct);

            (await user.Client.GetJsonAsync("/modules", Ct)).EnumerateArray().Select(x => x.GetString())
                .ShouldBe(["users", "roles", "notifications"], ignoreOrder: true);
        }

        [Fact]
        public async Task PostsWithoutTheBlogsTheyRequire_RefusesToStart()
        {
            var exception = await Should.ThrowAsync<PlatformStartupException>(
                () => SandboxApp.StartAsync(containers, ("Modules:Blogs:Enabled", "false")));

            exception.Message.ShouldContain("Modules:Blogs:Enabled");
        }

        [Fact]
        public async Task ApiAndWorker_HaveTheSameModules()
        {
            var (app, _) = await shared.GetAsync(containers);

            GetIds(app.WorkerServices).ShouldBe(GetIds(app.ApiServices), ignoreOrder: true);

            static IEnumerable<string> GetIds(IServiceProvider services)
            {
                return services.GetRequiredService<IModuleState>().ActiveModules.Select(x => x.Id);
            }
        }

        [Fact]
        public async Task Entities_AreOwnedByTheModuleOfTheirFolder()
        {
            var (app, _) = await shared.GetAsync(containers);
            await using var scope = app.ApiServices.CreateAsyncScope();
            var entities = scope.ServiceProvider.GetRequiredService<AppDbContext>().Model.GetEntityTypes().Select(x => x.ClrType);

            app.ApiServices.GetServices<ModuleOwnership>()
                .Select(x => (x.EntityType, $"sandbox.domain.{x.ModuleId}"))
                .ShouldBe(entities.Select(x => (x, x.Namespace!.ToLowerInvariant())), ignoreOrder: true);
        }
    }
}

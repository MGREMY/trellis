using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Tests.TestInfrastructure;
using MGremy.Platform.Modules;

namespace MGremy.Platform.AspNetCore.Tests.Authorization;

public sealed partial class EndpointPermissionsCheckTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional
    {
        [Fact]
        public async Task Start_EndpointRequiringAPermissionNoModuleDefines_Refuses()
        {
            var exception = await TestApi.StartExpectingFailureAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapGet("/x", () => "x").HasApiVersion(1.0).RequirePermission("alpha:delete")),
                TestApi.Enabled("alpha"));

            var problem = exception.ShouldBeOfType<PlatformStartupException>().Problems.ShouldHaveSingleItem();
            problem.ShouldContain("alpha:delete");
        }

        [Fact]
        public async Task Start_SeveralUnknownPermissions_ReportsThemAll()
        {
            var exception = await TestApi.StartExpectingFailureAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e =>
                {
                    e.MapGet("/x", () => "x").HasApiVersion(1.0).RequirePermission("alpha:delete");
                    e.MapGet("/y", () => "y").HasApiVersion(1.0).RequirePermission("alpha:export");
                }),
                TestApi.Enabled("alpha"));

            exception.ShouldBeOfType<PlatformStartupException>().Problems.Count.ShouldBe(2);
        }

        [Fact]
        public async Task Start_EndpointRequiringAPermissionOfItsModule_Starts()
        {
            await using var api = await TestApi.StartAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"));
        }

        [Fact]
        public async Task Start_WithoutUseModules_Refuses()
        {
            var exception = await TestApi.StartExpectingFailureAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"),
                useModules: false);

            exception.ShouldBeOfType<PlatformStartupException>().Problems.ShouldHaveSingleItem().ShouldContain("UseModules");
        }
    }
}

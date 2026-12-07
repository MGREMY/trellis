using System.Net;
using System.Net.Http.Json;
using MGremy.Platform.Abstractions.Errors;
using Sandbox.Blogs.Contracts;
using Sandbox.Modules.Tests.TestInfrastructure;
using Sandbox.Tests.Shared.Containers;

namespace Sandbox.Modules.Tests.Modules;

public sealed partial class BlogsModuleTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional(ContainersFixture containers, SharedApp shared)
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Create_NameTaken_IsRefusedEvenAtTheSameTime()
        {
            var (_, admin) = await shared.GetAsync(containers);
            var blog = new { name = $"Blog {Guid.NewGuid():N}" };

            var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => admin.Client.PostAsJsonAsync("/blogs", blog, Ct)));

            answers.Count(x => x.StatusCode == HttpStatusCode.Created).ShouldBe(1);
            answers.Count(x => x.StatusCode == HttpStatusCode.Conflict).ShouldBe(4);
            await admin.Client.PostAsJsonAsync("/blogs", blog, Ct).ShouldBeAsync(HttpStatusCode.Conflict, BlogsErrors.NameTaken);
        }

        [Fact]
        public async Task Create_NameTooLong_IsInvalid()
        {
            var (_, admin) = await shared.GetAsync(containers);

            await admin.Client.PostAsJsonAsync("/blogs", new { name = new string('a', 51) }, Ct)
                .ShouldBeAsync(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task List_FiltersAndSorts()
        {
            var (_, admin) = await shared.GetAsync(containers);
            var prefix = $"{Guid.NewGuid():N}";
            foreach (var name in new[] { "b", "a", "c" }) await admin.Client.CreateAsync("/blogs", new { name = $"{prefix} {name}" }, Ct);

            var response = await admin.Client.QueryAsync("/blogs", new
            {
                pageSize = 2,
                sortRequests = new[] { new { propertyName = "name", isDescending = true } },
                filterRequests = new[] { new { propertyName = "name", filterOperator = 6, value = prefix, filterLogic = 0 } },
            }, Ct);

            var page = await response.Content.ReadFromJsonAsync<Page>(Ct);
            page!.Data.Select(x => x.Name).ShouldBe([$"{prefix} c", $"{prefix} b"]);
            page.TotalPages.ShouldBe(2);
        }

        [Fact]
        public async Task List_UnknownProperty_IsInvalid()
        {
            var (_, admin) = await shared.GetAsync(containers);

            await admin.Client.QueryAsync("/blogs", new { sortRequests = new[] { new { propertyName = "nope", isDescending = true } } }, Ct)
                .ShouldBeAsync(HttpStatusCode.BadRequest, PlatformErrors.InvalidPaginationRequest);
        }

        [Fact]
        public async Task List_WithoutThePermission_IsRefused()
        {
            var (app, _) = await shared.GetAsync(containers);
            var user = await app.SignInAsync(Ct);

            await app.CreateClient().QueryAsync("/blogs", new { }, Ct).ShouldBeAsync(HttpStatusCode.Unauthorized);
            await user.Client.QueryAsync("/blogs", new { }, Ct).ShouldBeAsync(HttpStatusCode.Forbidden);
        }

        private sealed record Page(int TotalPages, Item[] Data);

        private sealed record Item(string Name);
    }
}

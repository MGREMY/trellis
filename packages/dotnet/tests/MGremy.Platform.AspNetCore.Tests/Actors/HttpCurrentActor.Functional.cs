using System.Net.Http.Json;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

namespace MGremy.Platform.AspNetCore.Tests.Actors;

public sealed partial class HttpCurrentActorTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task GetAsync_UserKnownToTheApplication_IsAUserActor()
        {
            await using var api = await StartAsync();
            var id = Guid.NewGuid();

            using var response = await api.Client.SendAsync(api.Client.Request(HttpMethod.Get, "/alpha/actor", id), Ct);

            (await response.Content.ReadFromJsonAsync<ActorBody>(Ct))!.Actor.ShouldBe($"user:{id}");
        }

        [Fact]
        public async Task GetAsync_AnonymousCaller_IsAnAnonymousActor()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.GetAsync("/alpha/actor", Ct);

            (await response.Content.ReadFromJsonAsync<ActorBody>(Ct))!.Actor.ShouldBe("anonymous");
        }

        [Fact]
        public async Task GetAsync_AuthenticatedCallerUnknownToTheApplication_IsAnAnonymousActor()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.SendAsync(api.Client.Request(HttpMethod.Get, "/alpha/actor"), Ct);

            (await response.Content.ReadFromJsonAsync<ActorBody>(Ct))!.Actor.ShouldBe("anonymous");
        }

        [Fact]
        public async Task GetAsync_CalledTwiceInARequest_ResolvesTheUserOnce()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.SendAsync(api.Client.Request(HttpMethod.Get, "/alpha/actor", Guid.NewGuid()), Ct);

            (await response.Content.ReadFromJsonAsync<ActorBody>(Ct))!.Cached.ShouldBeTrue();
            api.UserCalls.GetIdCalls.ShouldBe(1);
        }

        [Fact]
        public async Task GetAsync_NextRequest_ResolvesAgain()
        {
            await using var api = await StartAsync();
            var first = Guid.NewGuid();
            var second = Guid.NewGuid();

            using var one = await api.Client.SendAsync(api.Client.Request(HttpMethod.Get, "/alpha/actor", first), Ct);
            using var two = await api.Client.SendAsync(api.Client.Request(HttpMethod.Get, "/alpha/actor", second), Ct);

            (await one.Content.ReadFromJsonAsync<ActorBody>(Ct))!.Actor.ShouldBe($"user:{first}");
            (await two.Content.ReadFromJsonAsync<ActorBody>(Ct))!.Actor.ShouldBe($"user:{second}");
        }

        [Fact]
        public async Task ICurrentActor_InAnApi_IsTheActorOfTheRequestNotTheOneOfAHostWithoutHttp()
        {
            await using var api = await StartAsync();
            await using var scope = api.Services.CreateAsyncScope();

            scope.ServiceProvider.GetRequiredService<ICurrentActor>().GetType().Name.ShouldBe("HttpCurrentActor");
        }

        private static Task<TestApi> StartAsync()
        {
            return TestApi.StartAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"));
        }
    }
}

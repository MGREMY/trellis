using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Actors;
using MGremy.Platform.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Tests.Actors;

public sealed partial class ActorContextTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task GetAsync_NothingSet_IsAnAnonymousActor()
        {
            var actor = await new ActorContext().GetAsync(Ct);

            actor.Value.ShouldBeOfType<AnonymousActor>();
        }

        [Fact]
        public async Task GetAsync_ActorSet_IsThatActor()
        {
            var context = new ActorContext();

            context.Set(new SystemActor("blogs.purge-drafts"));

            (await context.GetAsync(Ct)).Value.ShouldBe(new SystemActor("blogs.purge-drafts"));
        }

        [Fact]
        public async Task GetAsync_ActorSetTwice_IsTheLastOne()
        {
            var context = new ActorContext();
            var id = Guid.NewGuid();

            context.Set(new SystemActor("first"));
            context.Set(new UserActor(id));

            (await context.GetAsync(Ct)).Value.ShouldBe(new UserActor(id));
        }

        [Fact]
        public async Task ICurrentActor_InAScope_IsTheActorContextOfTheScope()
        {
            using var host = TestHost.Build(m => m.Module<AlphaDefinition>((_, _) => { }), TestHost.Enabled("Modules:Alpha"));
            await using var scope = host.Services.CreateAsyncScope();

            scope.ServiceProvider.GetRequiredService<ActorContext>().Set(new SystemActor("job"));

            var actor = await scope.ServiceProvider.GetRequiredService<ICurrentActor>().GetAsync(Ct);
            actor.Value.ShouldBe(new SystemActor("job"));
        }

        [Fact]
        public async Task ICurrentActor_TwoScopes_AreIndependent()
        {
            using var host = TestHost.Build(m => m.Module<AlphaDefinition>((_, _) => { }), TestHost.Enabled("Modules:Alpha"));
            await using var first = host.Services.CreateAsyncScope();
            await using var second = host.Services.CreateAsyncScope();

            first.ServiceProvider.GetRequiredService<ActorContext>().Set(new SystemActor("job"));

            var actor = await second.ServiceProvider.GetRequiredService<ICurrentActor>().GetAsync(Ct);
            actor.Value.ShouldBeOfType<AnonymousActor>();
        }
    }
}

using MGremy.Platform.Abstractions.Actors;

namespace MGremy.Platform.Abstractions.Tests.Actors;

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
    }
}

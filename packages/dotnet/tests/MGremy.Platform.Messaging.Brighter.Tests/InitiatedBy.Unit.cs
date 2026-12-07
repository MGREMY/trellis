using MGremy.Platform.Abstractions.Actors;

namespace MGremy.Platform.Messaging.Brighter.Tests;

public sealed partial class InitiatedByTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Theory]
        [InlineData("user:0199d3c5-5a5c-7c39-9a0e-0d5bd1a3a001")]
        [InlineData("system:blogs.purge-drafts")]
        [InlineData("system:with:colon")]
        [InlineData("anonymous")]
        public void TryParse_FormattedActor_GivesItBack(string header)
        {
            InitiatedBy.TryParse(header, out var actor).ShouldBeTrue();

            InitiatedBy.Format(actor).ShouldBe(header);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("user:")]
        [InlineData("user:42")]
        [InlineData("system:")]
        [InlineData("system: ")]
        [InlineData("admin")]
        [InlineData("Anonymous")]
        public void TryParse_MalformedHeader_IsAnonymous(string? header)
        {
            InitiatedBy.TryParse(header, out var actor).ShouldBeFalse();

            (actor is AnonymousActor).ShouldBeTrue();
        }
    }
}

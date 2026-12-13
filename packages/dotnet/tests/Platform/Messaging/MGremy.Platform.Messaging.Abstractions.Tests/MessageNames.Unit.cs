using MGremy.Platform.Messaging.Abstractions.Tests.TestInfrastructure;

namespace MGremy.Platform.Messaging.Abstractions.Tests;

public sealed partial class MessageNamesTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void Message_Type_IsTheModuleThenTheTypeInKebabCase()
        {
            MessageNames.Message("blog-posts", typeof(AlphaMessage)).ShouldBe("blog-posts.alpha-message");
        }
    }
}

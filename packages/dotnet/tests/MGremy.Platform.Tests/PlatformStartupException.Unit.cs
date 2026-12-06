namespace MGremy.Platform.Tests;

public sealed partial class PlatformStartupExceptionTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void Message_Problems_ListsEachOneOnItsOwnLine()
        {
            var exception = new PlatformStartupException(["first", "second"]);

            exception.Problems.ShouldBe(["first", "second"]);
            exception.Message.ShouldBe($"The application cannot start:{Environment.NewLine}- first{Environment.NewLine}- second");
        }
    }
}

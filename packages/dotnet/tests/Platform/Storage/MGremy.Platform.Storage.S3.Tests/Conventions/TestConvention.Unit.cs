using MGremy.Tests.Shared.Conventions;

namespace MGremy.Platform.Storage.S3.Tests.Conventions;

public sealed partial class TestConventionTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void TestAssembly_FollowsTestConventions()
        {
            typeof(Unit).Assembly.ShouldFollowTestConventions();
        }
    }
}

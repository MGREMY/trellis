using Sandbox.Tests.Shared.Conventions;

namespace Sandbox.Host.Gateway.Tests.Conventions;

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

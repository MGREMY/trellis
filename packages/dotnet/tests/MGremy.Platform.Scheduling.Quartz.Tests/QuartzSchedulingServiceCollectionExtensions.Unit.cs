using MGremy.Platform.Scheduling.Quartz.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Scheduling.Quartz.Tests;

public sealed partial class QuartzSchedulingServiceCollectionExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void AddQuartzScheduling_BlankConnectionString_Throws(string connectionString)
        {
            Should.Throw<ArgumentException>(() => new ServiceCollection().AddQuartzScheduling<TestDbContext>(connectionString));
        }
    }
}

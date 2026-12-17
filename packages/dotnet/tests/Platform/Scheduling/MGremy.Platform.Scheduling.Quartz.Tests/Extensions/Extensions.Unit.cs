using MGremy.Platform.Scheduling.Abstractions.Extensions;
using MGremy.Platform.Scheduling.Quartz.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Scheduling.Quartz.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        public static TheoryData<string, Action<QuartzSchedulingOption>> BlankOptions => new()
        {
            { nameof(QuartzSchedulingOption.SchedulerName), o => o.SchedulerName = " " },
            { nameof(QuartzSchedulingOption.Group), o => o.Group = "" },
            { nameof(QuartzSchedulingOption.TablePrefix), o => o.TablePrefix = " " }
        };

        [Fact]
        public void UseQuartz_CalledTwice_Throws()
        {
            var services = new ServiceCollection().AddScheduling(s => s.UseQuartz());

            Should.Throw<InvalidOperationException>(() => services.AddScheduling(s => s.UseQuartz()));
        }

        [Theory]
        [MemberData(nameof(BlankOptions))]
        public void UseQuartz_BlankOption_Throws(string option, Action<QuartzSchedulingOption> configure)
        {
            var exception = Should.Throw<ArgumentException>(() => new ServiceCollection()
                .AddScheduling(s => s.UseQuartz(configure)));

            exception.ParamName.ShouldBe(option);
        }
    }
}

namespace MGremy.Platform.Scheduling.Quartz.Tests;

public sealed partial class CronConverterTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Theory]
        [InlineData("0 3 * * *", "0 0 3 * * ?")]
        [InlineData("* * * * *", "0 * * * * ?")]
        [InlineData("*/15 * * * *", "0 0,15,30,45 * * * ?")]
        [InlineData("0 2 1 * *", "0 0 2 1 * ?")]
        [InlineData("0 0 1,15 * *", "0 0 0 1,15 * ?")]
        [InlineData("0 9-17/4 * * *", "0 0 9,13,17 * * ?")]
        [InlineData("5/20 * * * *", "0 5,25,45 * * * ?")]
        [InlineData("0 0 * 1-3 *", "0 0 0 * 1,2,3 ?")]
        [InlineData("0 0 * jan,Mar *", "0 0 0 * 1,3 ?")]
        [InlineData("0 0 29 FEB *", "0 0 0 29 2 ?")]
        [InlineData("30 4 * * 1-5", "0 30 4 ? * 2,3,4,5,6")]
        [InlineData("0 0 * * 0", "0 0 0 ? * 1")]
        [InlineData("0 0 * * 7", "0 0 0 ? * 1")]
        [InlineData("0 0 * * 6", "0 0 0 ? * 7")]
        [InlineData("0 0 * * 5-7", "0 0 0 ? * 1,6,7")]
        [InlineData("0 0 * * FRI-MON", "0 0 0 ? * 1,2,6,7")]
        [InlineData("0 0 * * sat-sun", "0 0 0 ? * 1,7")]
        [InlineData("0 0 * * 5-1", "0 0 0 ? * 1,2,6,7")]
        [InlineData("0 0 * * 0-7", "0 0 0 * * ?")]
        [InlineData("0 0 * * */2", "0 0 0 ? * 1,3,5,7")]
        [InlineData("0 0 * * MON,WED,0", "0 0 0 ? * 1,2,4")]
        [InlineData("  0   3 *  * *  ", "0 0 3 * * ?")]
        public void TryConvert_ValidCron_GivesTheQuartzExpression(string cron, string expected)
        {
            CronConverter.TryConvert(cron, out var quartz, out var error).ShouldBeTrue(error);

            quartz.ShouldBe(expected);
        }

        [Theory]
        [InlineData("0 0 1 * 1", "cannot both be restricted")]
        [InlineData("0 0 1-7 * MON", "cannot both be restricted")]
        [InlineData("0 0 */2 * 1", "cannot both be restricted")]
        [InlineData("", "5 fields")]
        [InlineData("* * * *", "5 fields")]
        [InlineData("0 0 0 * * *", "5 fields")]
        [InlineData("@daily", "5 fields")]
        [InlineData("60 * * * *", "out of range")]
        [InlineData("* 24 * * *", "out of range")]
        [InlineData("* * 0 * *", "out of range")]
        [InlineData("* * 32 * *", "out of range")]
        [InlineData("* * * 0 *", "out of range")]
        [InlineData("* * * 13 *", "out of range")]
        [InlineData("* * * * 8", "out of range")]
        [InlineData("*/0 * * * *", "step")]
        [InlineData("*/x * * * *", "step")]
        [InlineData("30-10 * * * *", "backwards")]
        [InlineData("a * * * *", "not valid")]
        [InlineData("1- * * * *", "not valid")]
        [InlineData("1-2-3 * * * *", "not valid")]
        [InlineData("1/2/3 * * * *", "not valid")]
        [InlineData("0 0 L * *", "not valid")]
        [InlineData("0 0 ? * *", "not valid")]
        [InlineData("0 0 * * MONDAY", "not valid")]
        [InlineData("0 0 * FOO *", "not valid")]
        [InlineData("0 0 FRI * *", "not valid")]
        public void TryConvert_InvalidCron_IsRefusedWithAReason(string cron, string reason)
        {
            CronConverter.TryConvert(cron, out _, out var error).ShouldBeFalse();

            error.ShouldContain(reason);
        }
    }
}

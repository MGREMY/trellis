using MGremy.Platform.Messaging.Tests.TestInfrastructure;

namespace MGremy.Platform.Messaging.Tests.Receiving;

public sealed partial class InboxCleanerTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Start_Inbox_ForgetsWhatWasHandledBeforeTheRetention()
        {
            var now = new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);
            await using var host = new MessagingHost(o => o.InboxRetention = TimeSpan.FromDays(7), new FixedTimeProvider(now));

            await host.StartAsync(Ct);

            await Eventually.ShouldBeTrueAsync(() => host.Inbox.Cleaned.Count > 0, Ct);
            host.Inbox.Cleaned[0].ShouldBe(now.AddDays(-7));
        }
    }
}

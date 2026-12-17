using System.Diagnostics;
using MGremy.Platform.Messaging.Abstractions.Messages;
using MGremy.Platform.Messaging.Tests.TestInfrastructure;

namespace MGremy.Platform.Messaging.Tests.Receiving;

public sealed partial class MessageProcessorTests
{
    /// <summary>The messages are delivered to the queue of alpha by the broker in memory, the host being started.</summary>
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit : IAsyncLifetime
    {
        private const string Body = """{"title":"Hello"}""";

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly MessagingHost _host = new(o => o.Retries = 2);

        public async ValueTask InitializeAsync()
        {
            await _host.StartAsync(Ct);
        }

        public async ValueTask DisposeAsync()
        {
            await _host.DisposeAsync();
        }

        [Fact]
        public void Start_Handler_SubscribesItsQueueWithItsParallelism()
        {
            _host.Transport.Subscriptions[MessagingHost.Queue]
                .ShouldBe(new(MessagingHost.Queue, "alpha", "alpha.alpha-message", 1));
        }

        [Fact]
        public async Task Deliver_Message_IsHandledOnceWithItsBody()
        {
            await DeliverAsync(Message());

            _host.Recorder.Handlings.ShouldHaveSingleItem().Message.ShouldBe(new AlphaMessage("Hello"));
        }

        [Theory]
        [InlineData("user:6f9619ff-8b86-d011-b42d-00cf4fc964ff", "user:6f9619ff-8b86-d011-b42d-00cf4fc964ff")]
        [InlineData("system:blogs.cleanup", "system:blogs.cleanup")]
        [InlineData("anonymous", "anonymous")]
        public async Task Deliver_Actor_IsTheOneOfThePublisher(string initiatedBy, string expected)
        {
            await DeliverAsync(Message(initiatedBy: initiatedBy));

            _host.Recorder.Handlings.ShouldHaveSingleItem().Actor.ShouldBe(expected);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("user:not-a-guid")]
        [InlineData("system: ")]
        [InlineData("admin")]
        public async Task Deliver_InvalidActor_IsHandledAsAnonymous(string? initiatedBy)
        {
            await DeliverAsync(Message(initiatedBy: initiatedBy));

            _host.Recorder.Handlings.ShouldHaveSingleItem().Actor.ShouldBe("anonymous");
        }

        [Fact]
        public async Task Deliver_SameMessageTwice_IsHandledOnce()
        {
            var message = Message();

            await DeliverAsync(message);
            await DeliverAsync(message);

            _host.Recorder.Handlings.Count.ShouldBe(1);
        }

        [Fact]
        public async Task Deliver_HandlerFailsOnce_IsRunAgainInANewScope()
        {
            _host.Recorder.Failures = 1;

            await DeliverAsync(Message());

            var handlings = _host.Recorder.Handlings.ToList();
            handlings.Count.ShouldBe(2);
            handlings[1].Handler.ShouldNotBeSameAs(handlings[0].Handler);
        }

        [Fact]
        public async Task Deliver_HandlerFailsOnce_IsStillHandledOnceAfterwards()
        {
            _host.Recorder.Failures = 1;
            var message = Message();

            await DeliverAsync(message);
            await DeliverAsync(message);

            _host.Recorder.Handlings.Count.ShouldBe(2);
        }

        [Fact]
        public async Task Deliver_HandlerAlwaysFails_ThrowsAfterTheRetriesForTheErrorQueue()
        {
            _host.Recorder.Failures = int.MaxValue;

            await Should.ThrowAsync<InvalidOperationException>(() => DeliverAsync(Message()));

            // The first try and the 2 retries of the options
            _host.Recorder.Handlings.Count.ShouldBe(3);
        }

        [Fact]
        public async Task Deliver_HandlerAlwaysFails_CanBeHandledOnceFixed()
        {
            _host.Recorder.Failures = int.MaxValue;
            var message = Message();
            await Should.ThrowAsync<InvalidOperationException>(() => DeliverAsync(message));

            _host.Recorder.Failures = 0;
            await DeliverAsync(message);

            _host.Recorder.Handlings.Count.ShouldBe(4);
        }

        [Fact]
        public async Task Deliver_UnreadableBody_ThrowsForTheErrorQueue()
        {
            await Should.ThrowAsync<Exception>(() => DeliverAsync(Message(body: "not json")));

            _host.Recorder.Handlings.ShouldBeEmpty();
        }

        [Fact]
        public async Task Deliver_TraceOfThePublisher_IsContinued()
        {
            using var listener = new ActivityListener
            {
                ShouldListenTo = x => x.Name == "MGremy.Platform.Messaging",
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
            };
            ActivitySource.AddActivityListener(listener);
            var traceId = ActivityTraceId.CreateRandom();
            var traceParent = $"00-{traceId}-{ActivitySpanId.CreateRandom()}-01";

            await DeliverAsync(Message(traceParent: traceParent));

            _host.Recorder.Handlings.ShouldHaveSingleItem().TraceId.ShouldBe(traceId);
        }

        private static IncomingMessage Message(
            string body = Body,
            string? initiatedBy = "anonymous",
            string? traceParent = null)
        {
            return new IncomingMessage(Guid.NewGuid(), "alpha.alpha-message", body, initiatedBy, traceParent);
        }

        private Task DeliverAsync(IncomingMessage message)
        {
            return _host.Transport.DeliverAsync(MessagingHost.Queue, message, Ct);
        }
    }
}

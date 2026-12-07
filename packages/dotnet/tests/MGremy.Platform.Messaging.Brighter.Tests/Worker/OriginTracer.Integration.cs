using System.Diagnostics;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using MGremy.Platform.TestModules.Samples;
using MGremy.Tests.Shared.Containers;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Brighter.Tests.Worker;

public sealed partial class OriginTracerTests
{
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(MessagingCollection.Name)]
    public sealed class Integration(ContainersFixture containers, RabbitMqFixture rabbitMq) : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private MessagingEnvironment _environment = null!;

        public async ValueTask InitializeAsync()
        {
            _environment = await MessagingEnvironment.CreateAsync(containers, rabbitMq, Ct);
        }

        public ValueTask DisposeAsync()
        {
            return _environment.DisposeAsync();
        }

        // The sampler follows the decision of the publisher, as the default one of OpenTelemetry does
        [Theory]
        [InlineData(true, true)]
        [InlineData(true, false)]
        [InlineData(false, false)]
        public async Task Worker_ChainOfMessages_KeepsTheTraceOfThePublisher(bool listening, bool sampled)
        {
            using var listener = new ActivityListener
            {
                ShouldListenTo = x => listening && x.Name.StartsWith("paramore", StringComparison.OrdinalIgnoreCase),
                Sample = (ref ActivityCreationOptions<ActivityContext> x) =>
                    x.Parent.TraceId == default || x.Parent.TraceFlags.HasFlag(ActivityTraceFlags.Recorded)
                        ? ActivitySamplingResult.AllDataAndRecorded
                        : ActivitySamplingResult.None,
            };
            ActivitySource.AddActivityListener(listener);
            var script = new Script
            {
                Work = async call =>
                {
                    if (call.Handler == "alpha") await call.Services.GetRequiredService<IMessageBus>().SendAsync(new PurgeSamples(), Ct);
                },
            };
            var api = await _environment.StartApiAsync(Ct);
            await _environment.StartWorkerAsync(Ct, new HostSetup { Script = script });

            var traces = new List<string>();
            for (var i = 0; i < 2; i++)
            {
                using var request = new Activity("request").Start();
                request.ActivityTraceFlags = sampled ? ActivityTraceFlags.Recorded : ActivityTraceFlags.None;
                traces.Add(request.TraceId.ToString());
                await api.PublishAsync(Ct, Guid.NewGuid());
            }

            // Alpha, beta and the command sent by alpha, in each trace
            await Eventually.TrueAsync(() => script.Calls.Count == 6, Ct);
            script.Calls.Select(x => $"{x.TraceId} {x.Handler}")
                .ShouldBe(traces.SelectMany(x => new[] { $"{x} alpha", $"{x} beta", $"{x} purge" }), ignoreOrder: true);
        }
    }
}

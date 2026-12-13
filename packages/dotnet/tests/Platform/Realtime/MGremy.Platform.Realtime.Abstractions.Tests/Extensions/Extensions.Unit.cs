using MGremy.Platform.Realtime.Abstractions.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Realtime.Abstractions.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void AddRealtime_WithAnEngine_RegistersIt()
        {
            var signal = new FakeSignal();

            var provider = new ServiceCollection()
                .AddRealtime(r => r.Services.AddSingleton<IRealtimeSignal>(signal))
                .BuildServiceProvider();

            provider.GetRequiredService<IRealtimeSignal>().ShouldBeSameAs(signal);
        }

        [Fact]
        public void AddRealtime_NoEngine_Throws()
        {
            Should.Throw<InvalidOperationException>(() => new ServiceCollection().AddRealtime(_ => { }));
        }

        [Fact]
        public void AddRealtime_CalledTwice_Throws()
        {
            var services = new ServiceCollection()
                .AddRealtime(r => r.Services.AddSingleton<IRealtimeSignal>(new FakeSignal()));

            Should.Throw<InvalidOperationException>(() =>
                services.AddRealtime(r => r.Services.AddSingleton<IRealtimeSignal>(new FakeSignal())));
        }

        /// <summary>An engine that does nothing: these tests only check how it is registered.</summary>
        private sealed class FakeSignal : IRealtimeSignal
        {
            public Task PublishAsync(string channel, string payload, CancellationToken ct = default) =>
                Task.CompletedTask;

            public Task<IAsyncDisposable> SubscribeAsync(
                string channel,
                Func<string, Task> callback,
                CancellationToken ct = default) =>
                throw new NotSupportedException();
        }
    }
}

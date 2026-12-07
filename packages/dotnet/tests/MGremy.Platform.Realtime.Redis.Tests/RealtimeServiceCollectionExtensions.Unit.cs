using MGremy.Platform.Abstractions.Realtime;
using MGremy.Platform.Realtime.Redis.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Realtime.Redis.Tests;

public sealed partial class RealtimeServiceCollectionExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void AddRedisRealtimeSignal_BlankConnectionString_Throws(string connectionString)
        {
            Should.Throw<ArgumentException>(() => new ServiceCollection().AddRedisRealtimeSignal(connectionString));
        }

        [Fact]
        public async Task AddRedisRealtimeSignal_Resolved_IsOneInstanceForTheWholeHost()
        {
            await using var host = SignalHost.Start("localhost:1");
            using var scope = host.Services.CreateScope();

            scope.ServiceProvider.GetRequiredService<IRealtimeSignal>().ShouldBeSameAs(host.Signal);
        }

        [Fact]
        public async Task AddRedisRealtimeSignal_NothingUsedYet_DoesNotConnect()
        {
            // No Redis listens there: building the host and resolving the service is enough to prove it
            await using var host = SignalHost.Start("localhost:1");

            host.Signal.ShouldNotBeNull();
        }

        [Fact]
        public async Task PublishAsync_RedisUnreachable_ThrowsAndTriesAgainOnTheNextCall()
        {
            await using var host = SignalHost.Start("localhost:1,connectTimeout=500,connectRetry=1");

            await Should.ThrowAsync<Exception>(() => host.Signal.PublishAsync("channel", "payload", Ct));
            await Should.ThrowAsync<Exception>(() => host.Signal.PublishAsync("channel", "payload", Ct));
        }
    }
}

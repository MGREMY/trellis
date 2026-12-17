using MGremy.Platform.Realtime.Abstractions;
using MGremy.Platform.Realtime.Redis.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Realtime.Redis.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    /// <summary>No Redis listens on localhost:1: whatever works there never connected.</summary>
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private const string Unreachable = "localhost:1,connectTimeout=500,connectRetry=1";

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public async Task StartAsync_BlankConnectionString_Refuses(string connectionString)
        {
            await using var host = SignalHost.Start(connectionString);

            var exception = await Should.ThrowAsync<OptionsValidationException>(() => host.Application.StartAsync(Ct));

            exception.Message.ShouldContain("ConnectionString");
        }

        [Fact]
        public async Task StartAsync_NothingUsedYet_DoesNotConnect()
        {
            await using var host = SignalHost.Start(Unreachable);

            await Should.NotThrowAsync(() => host.Application.StartAsync(Ct));
            host.Signal.ShouldNotBeNull();
        }

        [Fact]
        public async Task UseRedis_Resolved_IsOneInstanceForTheWholeHost()
        {
            await using var host = SignalHost.Start(Unreachable);
            using var scope = host.Services.CreateScope();

            scope.ServiceProvider.GetRequiredService<IRealtimeSignal>().ShouldBeSameAs(host.Signal);
        }

        [Fact]
        public async Task PublishAsync_RedisUnreachable_ThrowsAndTriesAgainOnTheNextCall()
        {
            await using var host = SignalHost.Start(Unreachable);

            await Should.ThrowAsync<Exception>(() => host.Signal.PublishAsync("channel", "payload", Ct));
            await Should.ThrowAsync<Exception>(() => host.Signal.PublishAsync("channel", "payload", Ct));
        }
    }
}

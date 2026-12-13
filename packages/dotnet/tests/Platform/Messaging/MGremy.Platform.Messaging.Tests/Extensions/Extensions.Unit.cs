using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Abstractions.Transport;
using MGremy.Platform.Messaging.Extensions;
using MGremy.Platform.Messaging.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Messaging.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        public static TheoryData<string, Action<MessagingOption>> InvalidOptions => new()
        {
            { nameof(MessagingOption.Retries), o => o.Retries = -1 },
            { nameof(MessagingOption.BatchSize), o => o.BatchSize = 0 },
            { nameof(MessagingOption.RetryDelay), o => o.RetryDelay = TimeSpan.FromSeconds(-1) },
            { nameof(MessagingOption.SendInterval), o => o.SendInterval = TimeSpan.Zero },
            { nameof(MessagingOption.ClaimDuration), o => o.ClaimDuration = TimeSpan.Zero },
            { nameof(MessagingOption.InboxRetention), o => o.InboxRetention = TimeSpan.Zero }
        };

        [Fact]
        public void AddMessaging_NoStorage_RefusesNamingIt()
        {
            var exception = Should.Throw<PlatformStartupException>(() => new ServiceCollection().AddMessaging(_ => { }));

            exception.Problems.ShouldHaveSingleItem().ShouldContain("no storage");
        }

        [Fact]
        public void AddMessaging_ConsumersWithoutTransport_RefusesNamingIt()
        {
            var exception = Should.Throw<PlatformStartupException>(() => new ServiceCollection().AddMessaging(m =>
            {
                m.Services.AddSingleton<IOutboxStore>(new FakeOutbox());
                m.AddConsumers();
            }));

            exception.Problems.ShouldHaveSingleItem().ShouldContain("without a transport");
        }

        [Fact]
        public void AddMessaging_NoStorageNorTransportForConsumers_ReportsBoth()
        {
            var exception = Should.Throw<PlatformStartupException>(() => new ServiceCollection()
                .AddMessaging(m => m.AddConsumers()));

            exception.Problems.Count.ShouldBe(2);
        }

        [Fact]
        public void AddMessaging_PublishingOnly_NeedsNoTransport()
        {
            var services = new ServiceCollection()
                .AddMessaging(m => m.Services.AddSingleton<IOutboxStore>(new FakeOutbox()));

            services.ShouldContain(x => x.ServiceType == typeof(IMessageBus) && x.Lifetime == ServiceLifetime.Scoped);
            services.ShouldNotContain(x => x.ServiceType == typeof(IMessageTransport));
        }

        [Fact]
        public void AddMessaging_CalledTwice_Throws()
        {
            var services = new ServiceCollection()
                .AddMessaging(m => m.Services.AddSingleton<IOutboxStore>(new FakeOutbox()));

            Should.Throw<InvalidOperationException>(() =>
                services.AddMessaging(m => m.Services.AddSingleton<IOutboxStore>(new FakeOutbox())));
        }

        [Theory]
        [MemberData(nameof(InvalidOptions))]
        public async Task StartAsync_InvalidOption_Refuses(string option, Action<MessagingOption> configure)
        {
            await using var host = new MessagingHost(configure);

            var exception = await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(Ct));

            exception.Message.ShouldContain(option);
        }
    }
}

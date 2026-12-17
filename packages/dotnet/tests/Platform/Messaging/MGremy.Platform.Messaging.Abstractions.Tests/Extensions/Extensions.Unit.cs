using MGremy.Platform.Messaging.Abstractions.Extensions;
using MGremy.Platform.Messaging.Abstractions.Tests.TestInfrastructure;
using MGremy.Platform.Scheduling.Abstractions;
using MGremy.Platform.Scheduling.Abstractions.Extensions;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace MGremy.Platform.Messaging.Abstractions.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public void Send_Command_IsAScheduledTaskNamedAfterTheModuleAndTheCommand()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>(a => a.AddSchedules(s => s.Send<AlphaCommand>("0 3 * * *"))));

            var registration = host.Services.GetServices<ScheduleRegistration>().ShouldHaveSingleItem();

            registration.ModuleId.ShouldBe("alpha");
            registration.Name.ShouldBe("alpha.alpha-command");
            registration.Cron.ShouldBe("0 3 * * *");
        }

        [Fact]
        public async Task Send_Run_SendsANewCommandFromTheModule()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>(a => a.AddSchedules(s => s.Send<AlphaCommand>("0 3 * * *"))));
            var registration = host.Services.GetServices<ScheduleRegistration>().Single();
            var bus = Substitute.For<IMessageBus>();
            var services = new ServiceCollection().AddSingleton(bus).BuildServiceProvider();

            await registration.RunAsync(services, Ct);

            await bus.Received(1).SendAsync("alpha", new AlphaCommand(), Ct);
        }

        [Fact]
        public void AddConsumers_Services_AreTheServicesOfTheHost()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>(a => a.AddConsumers(c => c.Services.AddSingleton(new Marker()))));

            host.Services.GetService<Marker>().ShouldNotBeNull();
        }

        private sealed class Marker;
    }
}

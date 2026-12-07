using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Messaging;
using MGremy.Platform.Modules;
using MGremy.Platform.TestModules.Samples;
using MGremy.Platform.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Tests.Messaging;

public sealed partial class ConsumersBuilderTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void Handle_MessageOfAnotherModule_RegistersItsQueueUnderTheNameOfTheHandlingModule()
        {
            using var host = TestHost.Build(
                m => m
                    .Module<AlphaDefinition>((_, _) => { }, c => c.Handle<SampleMessage, SampleMessageHandler>())
                    .Module<SamplesModuleDefinition>((_, _) => { }),
                TestHost.Enabled("Modules:Alpha", "Modules:Samples"));

            host.Services.GetServices<MessageHandlerRegistration>().ShouldHaveSingleItem().ShouldBe(new MessageHandlerRegistration(
                "alpha",
                "samples",
                typeof(SampleMessage),
                typeof(SampleMessageHandler),
                "samples.sample-message",
                "alpha.on.samples.sample-message",
                1));
        }

        [Fact]
        public void Handle_MessageOfItsOwnModule_UsesItsOwnIdAsPublisher()
        {
            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }, c => c.Handle<AlphaMessage, AlphaMessageHandler>()),
                TestHost.Enabled("Modules:Alpha"));

            host.Services.GetServices<MessageHandlerRegistration>().ShouldHaveSingleItem().QueueName.ShouldBe("alpha.on.alpha.alpha-message");
        }

        [Fact]
        public void Handle_Handler_IsRegisteredAsScopedUnderItsOwnType()
        {
            var builder = TestHost.CreateBuilder(TestHost.Enabled("Modules:Alpha"));
            builder.AddModules(m => m.Module<AlphaDefinition>((_, _) => { }, c => c.Handle<AlphaMessage, AlphaMessageHandler>()));

            builder.Services.ShouldContain(x => x.ServiceType == typeof(AlphaMessageHandler) && x.Lifetime == ServiceLifetime.Scoped);
        }

        [Fact]
        public void Handle_MessageOfNoModule_Throws()
        {
            var exception = Should.Throw<InvalidOperationException>(() => TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }, c => c.Handle<string, StringHandler>()),
                TestHost.Enabled("Modules:Alpha")));

            exception.Message.ShouldContain("belongs to no module");
        }

        [Fact]
        public void Handle_ParallelismInTheConfigurationOfTheModule_IsTheOneOfThisMessageOnly()
        {
            var settings = TestHost.Enabled("Modules:Alpha", "Modules:Samples");
            settings["Modules:Alpha:Consumers:SampleMessage:Parallelism"] = "8";
            settings["Modules:Samples:Consumers:AlphaMessage:Parallelism"] = "5";

            using var host = TestHost.Build(
                m => m
                    .Module<AlphaDefinition>((_, _) => { }, c => c
                        .Handle<SampleMessage, SampleMessageHandler>()
                        .Handle<AlphaMessage, AlphaMessageHandler>())
                    .Module<SamplesModuleDefinition>((_, _) => { }),
                settings);

            host.Services.GetServices<MessageHandlerRegistration>().Select(x => (x.MessageType, x.Parallelism))
                .ShouldBe([(typeof(SampleMessage), 8), (typeof(AlphaMessage), 1)]);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("1.5")]
        [InlineData("many")]
        [InlineData("99999999999")]
        public void Handle_InvalidParallelism_RefusesToStartNamingTheSetting(string value)
        {
            var settings = TestHost.Enabled("Modules:Alpha");
            settings["Modules:Alpha:Consumers:AlphaMessage:Parallelism"] = value;

            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }, c => c.Handle<AlphaMessage, AlphaMessageHandler>()),
                settings));

            exception.Problems.ShouldHaveSingleItem()
                .ShouldBe($"'Modules:Alpha:Consumers:AlphaMessage:Parallelism' is '{value}': it must be a whole number, 1 or more.");
        }

        [Fact]
        public void Schedule_WithoutConfiguration_UsesTheCronOfTheModule()
        {
            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }, c => c.Schedule<AlphaCommand>("0 3 * * *")),
                TestHost.Enabled("Modules:Alpha"));

            host.Services.GetServices<ScheduleRegistration>().ShouldHaveSingleItem()
                .ShouldBe(new ScheduleRegistration("alpha", typeof(AlphaCommand), "alpha.alpha-command", "0 3 * * *"));
        }

        [Fact]
        public void Schedule_CronInTheConfigurationOfTheModule_OverridesTheDefault()
        {
            var settings = TestHost.Enabled("Modules:Alpha");
            settings["Modules:Alpha:Schedules:AlphaCommand"] = "*/5 * * * *";

            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }, c => c.Schedule<AlphaCommand>("0 3 * * *")),
                settings);

            host.Services.GetServices<ScheduleRegistration>().ShouldHaveSingleItem().Cron.ShouldBe("*/5 * * * *");
        }

        [Fact]
        public void Schedule_CronOfAnotherModuleOrCommand_IsIgnored()
        {
            var settings = TestHost.Enabled("Modules:Alpha");
            settings["Modules:BlogPosts:Schedules:AlphaCommand"] = "*/5 * * * *";
            settings["Modules:Alpha:Schedules:OtherCommand"] = "*/6 * * * *";

            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }, c => c.Schedule<AlphaCommand>("0 3 * * *")),
                settings);

            host.Services.GetServices<ScheduleRegistration>().ShouldHaveSingleItem().Cron.ShouldBe("0 3 * * *");
        }

        [Fact]
        public void Schedule_BlankCronInTheConfiguration_UsesTheCronOfTheModule()
        {
            var settings = TestHost.Enabled("Modules:Alpha");
            settings["Modules:Alpha:Schedules:AlphaCommand"] = " ";

            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }, c => c.Schedule<AlphaCommand>("0 3 * * *")),
                settings);

            host.Services.GetServices<ScheduleRegistration>().ShouldHaveSingleItem().Cron.ShouldBe("0 3 * * *");
        }

        [Fact]
        public void Services_Consumers_ExposeTheServicesOfTheHost()
        {
            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>((_, _) => { }, c => c.Services.AddSingleton(new Marker())),
                TestHost.Enabled("Modules:Alpha"));

            host.Services.GetService<Marker>().ShouldNotBeNull();
        }

        private sealed class Marker;

        private sealed class StringHandler : IMessageHandler<string>
        {
            public Task HandleAsync(string message, CancellationToken ct) => Task.CompletedTask;
        }
    }
}

using System.Text.Json;
using MGremy.Platform.Messaging.Abstractions.Consumers;
using MGremy.Platform.Messaging.Abstractions.Extensions;
using MGremy.Platform.Messaging.Abstractions.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Abstractions.Tests.Consumers;

public sealed partial class ConsumersBuilderTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public void Handle_MessageOfAnotherModule_RegistersItsQueueUnderTheNameOfTheHandlingModule()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>(_ => { })
                .Module<BetaDefinition>(b => b.AddConsumers(c => c.Handle<AlphaMessage, AlphaMessageHandler>("alpha"))));

            var registration = host.Services.GetServices<MessageHandlerRegistration>().ShouldHaveSingleItem();

            registration.ModuleId.ShouldBe("beta");
            registration.PublisherId.ShouldBe("alpha");
            registration.HandlerName.ShouldBe(nameof(AlphaMessageHandler));
            registration.MessageName.ShouldBe("alpha.alpha-message");
            registration.QueueName.ShouldBe("beta.on.alpha.alpha-message");
            registration.Parallelism.ShouldBe(1);
        }

        [Fact]
        public void Handle_MessageOfItsOwnModule_HasItsOwnQueue()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>(a => a.AddConsumers(c => c.Handle<AlphaMessage, AlphaMessageHandler>("alpha"))));

            host.Services.GetServices<MessageHandlerRegistration>().ShouldHaveSingleItem().QueueName
                .ShouldBe("alpha.on.alpha.alpha-message");
        }

        [Fact]
        public void Handle_SameMessageInTwoModules_GivesEachOneItsQueue()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>(a => a.AddConsumers(c => c.Handle<AlphaMessage, AlphaMessageHandler>("alpha")))
                .Module<BetaDefinition>(b => b.AddConsumers(c => c.Handle<AlphaMessage, OtherAlphaMessageHandler>("alpha"))));

            host.Services.GetServices<MessageHandlerRegistration>().Select(x => x.QueueName)
                .ShouldBe(["alpha.on.alpha.alpha-message", "beta.on.alpha.alpha-message"], ignoreOrder: true);
        }

        [Fact]
        public void Handle_TwoHandlersOfOneMessageInOneModule_IsReported()
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(m => m
                .Module<BetaDefinition>(b => b.AddConsumers(c => c
                    .Handle<AlphaMessage, AlphaMessageHandler>("alpha")
                    .Handle<AlphaMessage, OtherAlphaMessageHandler>("alpha")))));

            exception.Problems.ShouldHaveSingleItem().ShouldContain("'beta.on.alpha.alpha-message'");
        }

        [Fact]
        public void Handle_Handler_IsRegisteredAsScopedUnderItsOwnType()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>(a => a.AddConsumers(c => c.Handle<AlphaMessage, AlphaMessageHandler>("alpha"))));
            using var first = host.Services.CreateScope();
            using var second = host.Services.CreateScope();

            var handler = first.ServiceProvider.GetRequiredService<AlphaMessageHandler>();

            first.ServiceProvider.GetRequiredService<AlphaMessageHandler>().ShouldBeSameAs(handler);
            second.ServiceProvider.GetRequiredService<AlphaMessageHandler>().ShouldNotBeSameAs(handler);
        }

        [Fact]
        public async Task HandleAsync_Body_IsReadAsTheMessageAndGivenToTheHandlerOfTheScope()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>(a => a.AddConsumers(c => c.Handle<AlphaMessage, AlphaMessageHandler>("alpha"))));
            var registration = host.Services.GetServices<MessageHandlerRegistration>().Single();
            var id = Guid.NewGuid();
            using var scope = host.Services.CreateScope();

            await registration.HandleAsync(scope.ServiceProvider, $$"""{"id":"{{id}}","title":"Hello"}""", Ct);

            scope.ServiceProvider.GetRequiredService<AlphaMessageHandler>().Handled
                .ShouldBe([new AlphaMessage(id, "Hello")]);
        }

        [Fact]
        public async Task HandleAsync_NullBody_ThrowsWithoutCallingTheHandler()
        {
            using var host = TestHost.Build(m => m
                .Module<AlphaDefinition>(a => a.AddConsumers(c => c.Handle<AlphaMessage, AlphaMessageHandler>("alpha"))));
            var registration = host.Services.GetServices<MessageHandlerRegistration>().Single();
            using var scope = host.Services.CreateScope();

            await Should.ThrowAsync<JsonException>(() => registration.HandleAsync(scope.ServiceProvider, "null", Ct));

            scope.ServiceProvider.GetRequiredService<AlphaMessageHandler>().Handled.ShouldBeEmpty();
        }

        [Fact]
        public void Handle_ParallelismInTheConfigurationOfTheModule_IsTheOneOfThisMessageOnly()
        {
            using var host = TestHost.Build(
                m => m
                    .Module<AlphaDefinition>(a => a.AddConsumers(c => c.Handle<BetaMessage, BetaMessageHandler>("beta")))
                    .Module<BetaDefinition>(b => b.AddConsumers(c => c.Handle<AlphaMessage, AlphaMessageHandler>("alpha"))),
                new()
                {
                    ["Modules:Beta:Consumers:AlphaMessage:Parallelism"] = "8",
                    ["Modules:Alpha:Consumers:AlphaMessage:Parallelism"] = "5"
                });

            host.Services.GetServices<MessageHandlerRegistration>().Select(x => (x.QueueName, x.Parallelism))
                .ShouldBe([("alpha.on.beta.beta-message", 1), ("beta.on.alpha.alpha-message", 8)], ignoreOrder: true);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("1.5")]
        [InlineData("many")]
        [InlineData("99999999999")]
        public void Handle_InvalidParallelism_RefusesToStartNamingTheSetting(string value)
        {
            var exception = Should.Throw<PlatformStartupException>(() => TestHost.Build(
                m => m.Module<AlphaDefinition>(a => a.AddConsumers(c => c.Handle<AlphaMessage, AlphaMessageHandler>("alpha"))),
                new() { ["Modules:Alpha:Consumers:AlphaMessage:Parallelism"] = value }));

            exception.Problems.ShouldHaveSingleItem()
                .ShouldBe($"'Modules:Alpha:Consumers:AlphaMessage:Parallelism' is '{value}': it must be a whole number, 1 or more.");
        }

        [Fact]
        public void Handle_DisabledModule_RegistersNothing()
        {
            using var host = TestHost.Build(
                m => m.Module<AlphaDefinition>(a => a.AddConsumers(c => c.Handle<AlphaMessage, AlphaMessageHandler>("alpha"))),
                new() { ["Modules:Alpha:Enabled"] = "false" });

            host.Services.GetServices<MessageHandlerRegistration>().ShouldBeEmpty();
        }
    }
}

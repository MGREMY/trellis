using System.Diagnostics;
using System.Text.Json;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Messaging.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Tests.Publishing;

public sealed partial class MessageBusTests
{
    /// <summary>The bus of a scope, on an outbox in memory: the host is not started, nothing is sent.</summary>
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly MessagingHost _host = new();
        private AsyncServiceScope _scope;
        private IMessageBus _bus = null!;

        public ValueTask InitializeAsync()
        {
            _scope = _host.Services.CreateAsyncScope();
            _bus = _scope.ServiceProvider.GetRequiredService<IMessageBus>();

            return ValueTask.CompletedTask;
        }

        public async ValueTask DisposeAsync()
        {
            await _scope.DisposeAsync();
            await _host.DisposeAsync();
        }

        [Fact]
        public async Task PublishAsync_Message_IsSavedAtOnceWithItsNameAndBody()
        {
            await _bus.PublishAsync(AlphaDefinition.ModuleId, new AlphaMessage("Hello"), Ct);

            var message = _host.Outbox.Saved.ShouldHaveSingleItem();
            message.ModuleId.ShouldBe("alpha");
            message.Name.ShouldBe("alpha.alpha-message");
            JsonSerializer.Deserialize<AlphaMessage>(message.Body, JsonSerializerOptions.Web).ShouldBe(new AlphaMessage("Hello"));
            _host.Outbox.AddedToTheSave.ShouldBeEmpty();
        }

        [Fact]
        public async Task PublishOnSaveAsync_Message_IsAddedToTheSaveOfTheCaller()
        {
            await _bus.PublishOnSaveAsync(AlphaDefinition.ModuleId, new AlphaMessage("Hello"), Ct);

            _host.Outbox.AddedToTheSave.ShouldHaveSingleItem().Name.ShouldBe("alpha.alpha-message");
            _host.Outbox.Saved.ShouldBeEmpty();
        }

        [Fact]
        public async Task SendOnSaveAsync_Command_IsAddedToTheSaveOfTheCaller()
        {
            await _bus.SendOnSaveAsync(AlphaDefinition.ModuleId, new AlphaCommand(), Ct);

            _host.Outbox.AddedToTheSave.ShouldHaveSingleItem().Name.ShouldBe("alpha.alpha-command");
            _host.Outbox.Saved.ShouldBeEmpty();
        }

        [Fact]
        public async Task PublishAsync_MessageGivenAsABaseType_KeepsAllItsFields()
        {
            object message = new AlphaMessage("Hello");

            await _bus.PublishAsync(AlphaDefinition.ModuleId, message, Ct);

            var saved = _host.Outbox.Saved.ShouldHaveSingleItem();
            saved.Name.ShouldBe("alpha.alpha-message");
            saved.Body.ShouldContain("Hello");
        }

        [Fact]
        public async Task PublishAsync_DisabledModule_StillPublishes()
        {
            await _bus.PublishAsync(BetaDefinition.ModuleId, new AlphaMessage("Hello"), Ct);

            _host.Outbox.Saved.ShouldHaveSingleItem().ModuleId.ShouldBe("beta");
        }

        [Fact]
        public async Task SendAsync_ActiveModule_Sends()
        {
            await _bus.SendAsync(AlphaDefinition.ModuleId, new AlphaCommand(), Ct);

            _host.Outbox.Saved.ShouldHaveSingleItem().Name.ShouldBe("alpha.alpha-command");
        }

        [Fact]
        public async Task SendAsync_DisabledModule_ThrowsNamingItAndSendsNothing()
        {
            var exception = await Should.ThrowAsync<InvalidOperationException>(() =>
                _bus.SendAsync(BetaDefinition.ModuleId, new AlphaCommand(), Ct));

            exception.Message.ShouldContain("'beta'");
            _host.Outbox.Saved.ShouldBeEmpty();
        }

        [Fact]
        public async Task SendOnSaveAsync_DisabledModule_ThrowsAndAddsNothing()
        {
            await Should.ThrowAsync<InvalidOperationException>(() =>
                _bus.SendOnSaveAsync(BetaDefinition.ModuleId, new AlphaCommand(), Ct));

            _host.Outbox.AddedToTheSave.ShouldBeEmpty();
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public async Task PublishAsync_BlankModule_Throws(string moduleId)
        {
            await Should.ThrowAsync<ArgumentException>(() => _bus.PublishAsync(moduleId, new AlphaMessage("Hello"), Ct));
        }

        [Fact]
        public async Task PublishAsync_ActorOfTheScope_IsStoredWithTheMessage()
        {
            var userId = Guid.NewGuid();
            _scope.ServiceProvider.GetRequiredService<ActorContext>().Set(new UserActor(userId));

            await _bus.PublishAsync(AlphaDefinition.ModuleId, new AlphaMessage("Hello"), Ct);

            _host.Outbox.Saved.ShouldHaveSingleItem().InitiatedBy.ShouldBe($"user:{userId}");
        }

        [Fact]
        public async Task PublishAsync_NoActor_IsStoredAsAnonymous()
        {
            await _bus.PublishAsync(AlphaDefinition.ModuleId, new AlphaMessage("Hello"), Ct);

            _host.Outbox.Saved.ShouldHaveSingleItem().InitiatedBy.ShouldBe("anonymous");
        }

        [Fact]
        public async Task PublishAsync_InATrace_StoresIt()
        {
            using var activity = new Activity("request").SetIdFormat(ActivityIdFormat.W3C).Start();

            await _bus.PublishAsync(AlphaDefinition.ModuleId, new AlphaMessage("Hello"), Ct);

            _host.Outbox.Saved.ShouldHaveSingleItem().TraceParent.ShouldBe(activity.Id);
        }

        [Fact]
        public async Task PublishAsync_OutsideATrace_StoresNoTrace()
        {
            Activity.Current = null;

            await _bus.PublishAsync(AlphaDefinition.ModuleId, new AlphaMessage("Hello"), Ct);

            _host.Outbox.Saved.ShouldHaveSingleItem().TraceParent.ShouldBeNull();
        }

        [Fact]
        public async Task PublishAsync_TwoMessages_HaveIdsInTheOrderOfTheirCreation()
        {
            await _bus.PublishAsync(AlphaDefinition.ModuleId, new AlphaMessage("First"), Ct);
            await Task.Delay(2, Ct);
            await _bus.PublishAsync(AlphaDefinition.ModuleId, new AlphaMessage("Second"), Ct);

            var ids = _host.Outbox.Saved.Select(x => x.Id).ToList();
            ids.ShouldBe(ids.Order().ToList());
            ids.Distinct().Count().ShouldBe(2);
        }
    }
}

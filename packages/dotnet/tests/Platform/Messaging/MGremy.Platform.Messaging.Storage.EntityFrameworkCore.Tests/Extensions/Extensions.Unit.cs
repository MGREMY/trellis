using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Entities;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void AddMessagingTables_Default_NamesThemWithThePrefix()
        {
            var model = Model(new ModelBuilder());

            model.FindEntityType(typeof(OutboxMessage))!.GetTableName().ShouldBe("messaging_outbox");
            model.FindEntityType(typeof(InboxMessage))!.GetTableName().ShouldBe("messaging_inbox");
            model.FindEntityType(typeof(OutboxMessage))!.GetSchema().ShouldBeNull();
        }

        [Fact]
        public void AddMessagingTables_SchemaAndPrefix_AreUsedForBothTables()
        {
            var model = Model(new ModelBuilder(), o =>
            {
                o.Schema = "messaging";
                o.TablePrefix = "app_";
            });

            model.FindEntityType(typeof(OutboxMessage))!.GetTableName().ShouldBe("app_outbox");
            model.FindEntityType(typeof(InboxMessage))!.GetSchema().ShouldBe("messaging");
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void AddMessagingTables_BlankPrefix_Throws(string prefix)
        {
            var exception = Should.Throw<ArgumentException>(() => new ModelBuilder().AddMessagingTables(o => o.TablePrefix = prefix));

            exception.ParamName.ShouldBe(nameof(MessagingTablesOption.TablePrefix));
        }

        private static IMutableModel Model(ModelBuilder builder, Action<MessagingTablesOption>? configure = null)
        {
            builder.AddMessagingTables(configure);

            return builder.Model;
        }
    }
}

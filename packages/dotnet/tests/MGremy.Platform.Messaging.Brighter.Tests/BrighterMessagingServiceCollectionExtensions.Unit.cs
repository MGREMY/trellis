using System.Reflection;
using MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Messaging.Brighter.Tests;

public sealed partial class BrighterMessagingServiceCollectionExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Theory]
        [InlineData("", "amqp://localhost")]
        [InlineData("Host=localhost", " ")]
        public void AddBrighterMessaging_BlankConnectionString_Throws(string database, string rabbitMq)
        {
            Should.Throw<ArgumentException>(() => new ServiceCollection().AddBrighterMessaging<AppDbContext>(database, rabbitMq));
        }

        [Fact]
        public void AddInMemoryMessaging_BlankConnectionString_Throws()
        {
            Should.Throw<ArgumentException>(() => new ServiceCollection().AddInMemoryMessaging<AppDbContext>(" "));
        }

        [Fact]
        public void AddMessageBus_MessagingAlreadyAdded_Throws()
        {
            var services = new ServiceCollection().AddInMemoryMessaging<AppDbContext>("Host=localhost");

            Should.Throw<InvalidOperationException>(() => services.AddMessageBus<AppDbContext>());
        }

        // Brighter must stay replaceable: an application only sees the registration
        [Fact]
        public void Assembly_PublicTypes_AreTheRegistrationOnly()
        {
            typeof(BrighterMessagingServiceCollectionExtensions).Assembly.GetExportedTypes().Where(x => !x.IsNested)
                .ShouldBe([typeof(BrighterMessagingServiceCollectionExtensions)]);
        }

        [Fact]
        public void Assembly_References_NotAspNetCore()
        {
            typeof(BrighterMessagingServiceCollectionExtensions).Assembly.GetReferencedAssemblies()
                .ShouldNotContain((AssemblyName x) => x.Name!.StartsWith("Microsoft.AspNetCore"));
        }
    }
}

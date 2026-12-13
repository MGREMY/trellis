using MGremy.Platform.Messaging.Transport.RabbitMq.Tests.TestInfrastructure;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Messaging.Transport.RabbitMq.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Theory]
        [InlineData("")]
        [InlineData("localhost:5672")]
        public async Task StartAsync_ConnectionStringNotAnAddress_Refuses(string connectionString)
        {
            var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            TransportServices.AddTo(builder.Services, connectionString);
            using var host = builder.Build();

            var exception = await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(Ct));

            exception.Message.ShouldContain("ConnectionString");
        }
    }
}

using MGremy.Platform.Caching.FusionCache.Redis.Tests.TestInfrastructure;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Caching.FusionCache.Redis.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    /// <summary>No Redis listens on localhost:1: whatever works there never connected.</summary>
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public async Task StartAsync_BlankConnectionString_Refuses(string connectionString)
        {
            using var host = CacheHost.Start(connectionString);

            var exception = await Should.ThrowAsync<OptionsValidationException>(() => host.Application.StartAsync(Ct));

            exception.Message.ShouldContain("ConnectionString");
        }
    }
}

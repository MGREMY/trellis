using MGremy.Platform.Storage.S3.Tests.TestInfrastructure;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Storage.S3.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        public static TheoryData<string, Action<S3Option>> InvalidOptions => new()
        {
            { "Bucket", o => o.Region = "eu-west-3" },
            { "Region", o => o.Bucket = "files" },
            { "ServiceUrl", o => { o.Bucket = "files"; o.ServiceUrl = "not an address"; } },
            { "SecretKey", o => { o.Bucket = "files"; o.Region = "eu-west-3"; o.AccessKey = "key"; } },
            { "AccessKey", o => { o.Bucket = "files"; o.Region = "eu-west-3"; o.SecretKey = "secret"; } }
        };

        [Theory]
        [MemberData(nameof(InvalidOptions))]
        public async Task StartAsync_InvalidOption_Refuses(string option, Action<S3Option> configure)
        {
            using var host = S3Host.Build(configure);

            var exception = await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(Ct));

            exception.Message.ShouldContain(option);
        }
    }
}

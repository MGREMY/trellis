using MGremy.Platform.Scheduling.Abstractions.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Scheduling.Abstractions.Tests.Extensions;

public sealed partial class ExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void AddScheduling_Engine_IsGivenTheServicesOfTheHost()
        {
            var services = new ServiceCollection();
            IServiceCollection? given = null;

            services.AddScheduling(s => given = s.Services);

            given.ShouldBeSameAs(services);
        }
    }
}

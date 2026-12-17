using MGremy.Platform.Caching.Abstractions;

namespace MGremy.Platform.Caching.Abstractions.Tests;

public sealed partial class CacheResultTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Fact]
        public void Miss_HasNoValue()
        {
            var result = CacheResult<string>.Miss;

            result.HasValue.ShouldBeFalse();
            result.Value.ShouldBeNull();
        }

        [Fact]
        public void Hit_OfNull_StillHasValue()
        {
            var result = new CacheResult<string?>(true, null);

            result.HasValue.ShouldBeTrue();
            result.ShouldNotBe(CacheResult<string?>.Miss);
        }
    }
}

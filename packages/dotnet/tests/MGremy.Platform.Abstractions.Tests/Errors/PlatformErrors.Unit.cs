using System.Text.RegularExpressions;
using MGremy.Platform.Abstractions.Errors;

namespace MGremy.Platform.Abstractions.Tests.Errors;

public sealed partial class PlatformErrorsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed partial class Unit
    {
        [GeneratedRegex("^[a-z]+(_[a-z]+)*$")]
        private static partial Regex SnakeCase();

        [Fact]
        public void Codes_AreSnakeCaseWithoutDot()
        {
            Codes().ShouldAllBe(code => SnakeCase().IsMatch(code));
        }

        [Fact]
        public void Codes_AreUnique()
        {
            Codes().ShouldBeUnique();
        }

        private static string[] Codes() =>
            typeof(PlatformErrors)
                .GetFields()
                .Where(f => f.IsLiteral)
                .Select(f => (string)f.GetRawConstantValue()!)
                .ToArray();
    }
}

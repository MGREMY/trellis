using System.Text.RegularExpressions;

namespace MGremy.Platform.Abstractions.Tests;

public sealed partial class PlatformConstantsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed partial class Unit
    {
        [GeneratedRegex("^[a-z]+(_[a-z]+)*$")]
        private static partial Regex SnakeCase();

        [Fact]
        public void Errors_AreSnakeCaseWithoutDot()
        {
            Codes().ShouldAllBe(code => SnakeCase().IsMatch(code));
        }

        [Fact]
        public void Errors_AreUnique()
        {
            Codes().ShouldBeUnique();
        }

        private static string[] Codes() =>
            typeof(PlatformConstants.Errors)
                .GetFields()
                .Where(f => f.IsLiteral)
                .Select(f => (string)f.GetRawConstantValue()!)
                .ToArray();
    }
}

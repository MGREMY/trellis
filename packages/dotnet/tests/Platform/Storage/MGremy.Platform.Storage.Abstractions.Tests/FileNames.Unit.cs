namespace MGremy.Platform.Storage.Abstractions.Tests;

public sealed partial class FileNamesTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Theory]
        [InlineData("file.txt")]
        [InlineData("work/2026/a.txt")]
        [InlineData("..file")]
        public void ThrowIfInvalid_RelativeName_Accepts(string name)
        {
            Should.NotThrow(() => FileNames.ThrowIfInvalid(name));
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("/etc/passwd")]
        [InlineData("sub\\file.txt")]
        [InlineData("..")]
        [InlineData("../outside.txt")]
        [InlineData("sub/../inside.txt")]
        public void ThrowIfInvalid_NameLeavingTheFolder_Throws(string name)
        {
            Should.Throw<ArgumentException>(() => FileNames.ThrowIfInvalid(name)).ParamName.ShouldBe("fileName");
        }
    }
}

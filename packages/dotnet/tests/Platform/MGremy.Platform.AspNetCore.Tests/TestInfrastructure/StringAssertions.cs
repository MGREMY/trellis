namespace MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

public static class StringAssertions
{
    /// <summary>Checks that a text holds every part, in any order.</summary>
    public static void ShouldContainAll(this string actual, params string[] parts)
    {
        foreach (var part in parts)
            actual.ShouldContain(part);
    }
}

namespace MGremy.Platform.TestModules.Samples;

public static class SamplesModule
{
    public const string Id = "samples";
}

public static class SamplesPermissions
{
    public const string Read = $"{SamplesModule.Id}:read";
    public const string Write = $"{SamplesModule.Id}:write";

    public static readonly IReadOnlyList<string> All = [Read, Write];
}

public sealed record SampleMessage(Guid Id);

public sealed record PurgeSamples;

namespace MyApp.Modules.SampleItems.Contracts;

public static class SampleItemsPermissions
{
    public const string Read = $"{SampleItemsModule.Id}:read";
    public const string Write = $"{SampleItemsModule.Id}:write";

    public static readonly IReadOnlyList<string> All = [Read, Write];
}

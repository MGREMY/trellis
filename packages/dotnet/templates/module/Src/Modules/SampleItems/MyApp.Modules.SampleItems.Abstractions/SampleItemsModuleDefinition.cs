using MGremy.Platform.Abstractions.Modules;
using MyApp.Modules.SampleItems.Contracts;

namespace MyApp.Modules.SampleItems.Abstractions;

public sealed class SampleItemsModuleDefinition : IModuleDefinition
{
    public string Id => SampleItemsModule.Id;
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => SampleItemsPermissions.All;
}

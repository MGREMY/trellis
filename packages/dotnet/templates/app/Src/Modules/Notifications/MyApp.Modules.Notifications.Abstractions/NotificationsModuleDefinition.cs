using MGremy.Platform.Abstractions.Modules;
using MyApp.Modules.Notifications.Contracts;

namespace MyApp.Modules.Notifications.Abstractions;

public sealed class NotificationsModuleDefinition : IModuleDefinition
{
    public string Id => NotificationsModule.Id;
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

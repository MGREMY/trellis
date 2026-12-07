using MGremy.Platform.Abstractions.Modules;
using Sandbox.Notifications.Contracts;

namespace Sandbox.Notifications.Abstractions;

public sealed class NotificationsModuleDefinition : IModuleDefinition
{
    public string Id => NotificationsModule.Id;

    public IReadOnlyList<string> Requires => [];

    public IReadOnlyList<string> Optional => [];

    public IReadOnlyList<string> Permissions => [];
}

using MGremy.Platform.Abstractions.Modules;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Abstractions;

public sealed class RolesModuleDefinition : IModuleDefinition
{
    public string Id => RolesModule.Id;

    public IReadOnlyList<string> Requires => [];

    public IReadOnlyList<string> Optional => [];

    public IReadOnlyList<string> Permissions => RolesPermissions.All;
}

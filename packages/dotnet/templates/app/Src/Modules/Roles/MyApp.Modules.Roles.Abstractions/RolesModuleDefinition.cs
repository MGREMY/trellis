using MGremy.Platform.Abstractions.Modules;
using MyApp.Modules.Roles.Contracts;
using MyApp.Modules.Users.Contracts;

namespace MyApp.Modules.Roles.Abstractions;

public sealed class RolesModuleDefinition : IModuleDefinition
{
    public string Id => RolesModule.Id;
    public IReadOnlyList<string> Requires => [UsersModule.Id];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => RolesPermissions.All;
}

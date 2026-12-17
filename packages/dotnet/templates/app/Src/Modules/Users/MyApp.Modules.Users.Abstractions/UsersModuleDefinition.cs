using MGremy.Platform.Abstractions.Modules;
using MyApp.Modules.Roles.Contracts;
using MyApp.Modules.Users.Contracts;

namespace MyApp.Modules.Users.Abstractions;

public sealed class UsersModuleDefinition : IModuleDefinition
{
    public string Id => UsersModule.Id;
    public IReadOnlyList<string> Requires => [RolesModule.Id];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => UsersPermissions.All;
}

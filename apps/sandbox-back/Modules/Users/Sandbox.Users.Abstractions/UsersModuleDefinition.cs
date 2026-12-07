using MGremy.Platform.Abstractions.Modules;
using Sandbox.Users.Contracts;

namespace Sandbox.Users.Abstractions;

public sealed class UsersModuleDefinition : IModuleDefinition
{
    public string Id => UsersModule.Id;

    public IReadOnlyList<string> Requires => [];

    public IReadOnlyList<string> Optional => [];

    public IReadOnlyList<string> Permissions => UsersPermissions.All;
}

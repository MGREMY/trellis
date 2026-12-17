using MGremy.Platform.Abstractions.Services;

namespace MyApp.Modules.Roles.Abstractions.Services;

/// <summary>Grants a permission to a role, or takes it back.</summary>
public interface IRoleSetPermission : IServiceAsync<IRoleSetPermission.Request>
{
    public sealed record Request(Guid RoleId, string Key, bool Granted);
}

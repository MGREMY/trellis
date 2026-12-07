using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Roles.Abstractions;

/// <summary>Grants or revokes one permission.</summary>
public interface IRolePermissionSet : IServiceAsync<IRolePermissionSet.Request>
{
    public sealed record Request(Guid RoleId, string Key, bool Granted);
}

using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Roles.Abstractions;

/// <summary>Every permission of the active modules, granted or not; with <c>All</c>, also those granted by an inactive module.</summary>
public interface IRolePermissionList : IServiceAsync<IRolePermissionList.Request, RolePermissionServiceResponse[]>
{
    public sealed record Request(Guid RoleId, bool All);
}

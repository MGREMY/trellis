using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Roles.Abstractions;

/// <summary>Gives a role to a user, or takes it back.</summary>
public interface IUserRoleSet : IServiceAsync<IUserRoleSet.Request>
{
    public sealed record Request(Guid UserId, Guid RoleId, bool Assigned);
}

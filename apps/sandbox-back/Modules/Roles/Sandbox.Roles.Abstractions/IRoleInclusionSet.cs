using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Roles.Abstractions;

/// <summary>Includes a role in another one, or stops to.</summary>
public interface IRoleInclusionSet : IServiceAsync<IRoleInclusionSet.Request>
{
    public sealed record Request(Guid RoleId, Guid IncludedRoleId, bool Included);
}

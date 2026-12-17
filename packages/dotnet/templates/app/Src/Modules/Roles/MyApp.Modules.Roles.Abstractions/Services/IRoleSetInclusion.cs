using MGremy.Platform.Abstractions.Services;

namespace MyApp.Modules.Roles.Abstractions.Services;

/// <summary>Makes a role give, or no longer give, the permissions of another one.</summary>
public interface IRoleSetInclusion : IServiceAsync<IRoleSetInclusion.Request>
{
    public sealed record Request(Guid RoleId, Guid IncludedRoleId, bool Granted);
}

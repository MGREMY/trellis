using MGremy.Platform.Abstractions.Services;

namespace MyApp.Modules.Roles.Abstractions.Services;

/// <summary>Gives a role to a user, or takes it back.</summary>
public interface IRoleSetUser : IServiceAsync<IRoleSetUser.Request>
{
    public sealed record Request(Guid RoleId, Guid UserId, bool Granted);
}

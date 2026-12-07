using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Roles.Abstractions;

public interface IRoleUpdate : IServiceAsync<IRoleUpdate.Request, RoleServiceResponse>
{
    public sealed record Request(Guid Id, string Name, uint Version);
}

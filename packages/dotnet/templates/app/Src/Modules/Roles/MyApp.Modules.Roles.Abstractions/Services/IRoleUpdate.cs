using MGremy.Platform.Abstractions.Services;
using MyApp.Modules.Roles.Abstractions.Responses;

namespace MyApp.Modules.Roles.Abstractions.Services;

/// <summary>Renames a role. It is a conflict when the role changed since the version of the request.</summary>
public interface IRoleUpdate : IServiceAsync<IRoleUpdate.Request, RoleServiceResponse>
{
    public sealed record Request(Guid Id, string Name, uint Version);
}

using MGremy.Platform.Abstractions.Services;
using MyApp.Modules.Roles.Abstractions.Responses;

namespace MyApp.Modules.Roles.Abstractions.Services;

/// <summary>Creates a role, without any permission.</summary>
public interface IRoleCreate : IServiceAsync<IRoleCreate.Request, RoleServiceResponse>
{
    public sealed record Request(string Name);
}

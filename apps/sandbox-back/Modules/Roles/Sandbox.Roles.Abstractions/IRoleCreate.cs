using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Roles.Abstractions;

/// <summary>Creates a role from its name, without permission.</summary>
public interface IRoleCreate : IServiceAsync<string, RoleServiceResponse>;

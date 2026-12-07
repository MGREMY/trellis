using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Roles.Abstractions;

public interface IRoleGetById : IServiceAsync<Guid, RoleServiceResponse>;

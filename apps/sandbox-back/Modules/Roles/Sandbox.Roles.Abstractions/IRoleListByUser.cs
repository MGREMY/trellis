using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Roles.Abstractions;

public interface IRoleListByUser : IServiceAsync<Guid, RoleServiceResponse[]>;

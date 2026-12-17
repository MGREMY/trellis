using MGremy.Platform.Abstractions.Services;
using MyApp.Modules.Roles.Abstractions.Responses;

namespace MyApp.Modules.Roles.Abstractions.Services;

public interface IRoleGetById : IServiceAsync<Guid, RoleServiceResponse>;

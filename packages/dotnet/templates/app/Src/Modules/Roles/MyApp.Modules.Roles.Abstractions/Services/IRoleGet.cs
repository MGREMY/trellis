using MGremy.Platform.Abstractions.Services;
using MyApp.Modules.Roles.Abstractions.Responses;
using MyApp.Services.Abstractions.Requests;
using MyApp.Services.Abstractions.Responses;

namespace MyApp.Modules.Roles.Abstractions.Services;

public interface IRoleGet : IServiceAsync<PaginationServiceRequest, PaginationServiceResponse<RoleServiceResponse>>;

using MGremy.Pagination;
using MGremy.Platform.Abstractions.Services;
using Sandbox.Common;

namespace Sandbox.Roles.Abstractions;

public interface IRoleList : IServiceAsync<PaginationRequest, PaginationResponse<RoleServiceResponse>>;

using MGremy.Pagination;
using MGremy.Platform.Abstractions.Services;
using Sandbox.Common;

namespace Sandbox.Users.Abstractions;

public interface IUserList : IServiceAsync<PaginationRequest, PaginationResponse<UserServiceResponse>>;

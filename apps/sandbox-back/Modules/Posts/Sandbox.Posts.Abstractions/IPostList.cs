using MGremy.Pagination;
using MGremy.Platform.Abstractions.Services;
using Sandbox.Common;

namespace Sandbox.Posts.Abstractions;

public interface IPostList : IServiceAsync<PaginationRequest, PaginationResponse<PostServiceResponse>>;

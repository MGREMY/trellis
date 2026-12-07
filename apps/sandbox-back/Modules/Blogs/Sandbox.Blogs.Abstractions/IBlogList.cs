using MGremy.Pagination;
using MGremy.Platform.Abstractions.Services;
using Sandbox.Common;

namespace Sandbox.Blogs.Abstractions;

public interface IBlogList : IServiceAsync<PaginationRequest, PaginationResponse<BlogServiceResponse>>;

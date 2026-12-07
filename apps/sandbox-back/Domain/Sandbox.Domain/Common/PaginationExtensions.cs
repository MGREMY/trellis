using MGremy.Pagination;
using Microsoft.EntityFrameworkCore;
using Sandbox.Common;

namespace Sandbox.Domain.Common;

public static class PaginationExtensions
{
    extension<T>(IQueryable<T> page)
    {
        /// <summary>Reads the page built by <c>ProcessPaginationRequest</c>, with its <c>countAsync</c>.</summary>
        public async Task<PaginationResponse<T>> ToPageAsync(
            PaginationRequest request,
            Func<CancellationToken, Task<int>> countAsync,
            CancellationToken ct)
        {
            var totalPages = (int)Math.Ceiling((double)await countAsync(ct) / request.PageSize);

            return new PaginationResponse<T>(
                request.PageNumber,
                request.PageSize,
                request.PageNumber < totalPages,
                request.PageNumber > 1,
                totalPages,
                await page.ToArrayAsync(ct));
        }
    }
}

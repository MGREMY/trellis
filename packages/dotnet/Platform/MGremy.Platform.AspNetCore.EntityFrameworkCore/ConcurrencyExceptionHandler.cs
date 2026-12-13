using MGremy.Platform.Abstractions;
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Errors.Extensions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace MGremy.Platform.AspNetCore.EntityFrameworkCore;

/// <summary>
///     Answers 409 when a service lets a concurrency conflict go through. Any other exception is left to the handlers of
///     the host, then to the default one: a 500 that says nothing of the exception.
/// </summary>
internal sealed class ConcurrencyExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateConcurrencyException) return false;

        await ServiceErrorResponse.Conflict(PlatformConstants.Errors.ConcurrencyConflict)
            .ToProblem()
            .ExecuteAsync(httpContext);

        return true;
    }
}

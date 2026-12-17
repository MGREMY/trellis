using Microsoft.AspNetCore.Diagnostics;
using MyApp.Services.Abstractions.Requests;

namespace MyApp.Host.Api;

/// <summary>
///     Answers 400 when a list is filtered or sorted on something it does not support: always an error of the caller.
/// </summary>
internal sealed class PaginationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not InvalidPaginationRequestException)
            return false;

        await TypedResults.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            detail: exception.Message,
            extensions: new Dictionary<string, object?> { ["code"] = ApiConstant.Error.InvalidPaginationRequest }
        ).ExecuteAsync(context);

        return true;
    }
}

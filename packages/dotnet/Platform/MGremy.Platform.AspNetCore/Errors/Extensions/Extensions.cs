using System.Text.Json;
using MGremy.Platform.Abstractions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MGremy.Platform.AspNetCore.Errors.Extensions;

/// <summary>
///     Translates the errors of the services to HTTP.
/// </summary>
public static class Extensions
{
    extension(ServiceErrorResponse error)
    {
        /// <summary>
        ///     Creates the problem details of the error: 404, 409, 403 or 400, with its <c>code</c> and its <c>params</c>.
        /// </summary>
        /// <returns>The HTTP result.</returns>
        /// <example>
        ///     <code>
        /// return await service.ExecuteAsync(id, ct) switch
        /// {
        ///     ServiceErrorResponse error => error.ToProblem(),
        ///     BlogModel blog => TypedResults.Ok(BlogApiResponse.From(blog)),
        /// };
        ///     </code>
        /// </example>
        public ProblemHttpResult ToProblem()
        {
            var (status, code, @params) = error switch
            {
                NotFoundError e => (StatusCodes.Status404NotFound, e.Code, e.Params),
                ConflictError e => (StatusCodes.Status409Conflict, e.Code, e.Params),
                ForbiddenError e => (StatusCodes.Status403Forbidden, e.Code, e.Params),
                InvalidError e => (StatusCodes.Status400BadRequest, e.Code, e.Params),
            };

            return TypedResults.Problem(statusCode: status, extensions: new Dictionary<string, object?>
            {
                ["code"] = code,
                ["params"] = @params?.ToDictionary(x => JsonNamingPolicy.CamelCase.ConvertName(x.Key), x => x.Value)
            });
        }
    }
}

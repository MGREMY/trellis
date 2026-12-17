using System.Security.Claims;
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Authorization.Extensions;
using MGremy.Platform.AspNetCore.Errors.Extensions;
using MGremy.Platform.AspNetCore.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.IdentityModel.JsonWebTokens;
using MyApp.Host.Api.Contracts.Requests;
using MyApp.Host.Api.Contracts.Responses;
using MyApp.Modules.Users.Abstractions.Responses;
using MyApp.Modules.Users.Abstractions.Services;
using MyApp.Modules.Users.Contracts;
using MyApp.Modules.Users.Endpoints.Responses;
using MyApp.Services.Abstractions.Responses;

namespace MyApp.Modules.Users.Endpoints.Endpoints;

internal static class UserEndpoint
{
    extension(ModuleEndpointRouteBuilder builder)
    {
        public void MapUserV1()
        {
            var api = builder.MapGroup(string.Empty)
                .HasApiVersion(1.0);

            api.MapMethods(string.Empty, ["QUERY"], V1.Get)
                .Produces<PaginationApiResponse<UserApiResponse>>()
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .RequirePermission(UsersPermissions.Read);

            api.MapGet("search", V1.Search)
                .Produces<IEnumerable<SearchItemApiResponse>>()
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .RequirePermission(UsersPermissions.Read);

            api.MapGet("me", V1.GetMe)
                .Produces<UserApiResponse>()
                .ProducesProblem(StatusCodes.Status404NotFound);

            api.MapGet("{id:guid}", V1.GetById)
                .Produces<UserApiResponse>()
                .ProducesProblem(StatusCodes.Status404NotFound)
                .RequirePermission(UsersPermissions.Read);

            api.MapDelete("{id:guid}", V1.DeleteById)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequirePermission(UsersPermissions.Write);

            api.MapPost("sync", V1.Sync)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status403Forbidden);
        }
    }

    private static class V1
    {
        public static async Task<IResult> Get(
            [FromBody] PaginationApiRequest req,
            [FromServices] IUserGet service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(req.ToServiceRequest(), ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                PaginationServiceResponse<UserServiceResponse> response => TypedResults.Ok(
                    new PaginationApiResponse<UserApiResponse>(response)
                    {
                        Data = response.Data.Select(x => new UserApiResponse(x))
                    })
            };
        }

        public static async Task<IResult> Search(
            [AsParameters] SearchApiRequest req,
            [FromServices] IUserSearch service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(req.ToServiceRequest(), ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                SearchItemServiceResponse[] response => TypedResults.Ok(
                    response.Select(x => new SearchItemApiResponse(x)))
            };
        }

        public static async Task<IResult> GetMe(
            [FromServices] ICurrentUser currentUser,
            [FromServices] IUserGetById service,
            CancellationToken ct = default)
        {
            if (await currentUser.GetIdAsync(ct) is not { } id)
                return ServiceErrorResponse.NotFound(UsersErrors.NotFound).ToProblem();

            return await GetById(id, service, ct);
        }

        public static async Task<IResult> GetById(
            [FromRoute] Guid id,
            [FromServices] IUserGetById service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(id, ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                UserServiceResponse response => TypedResults.Ok(new UserApiResponse(response))
            };
        }

        public static async Task<IResult> DeleteById(
            [FromRoute] Guid id,
            [FromServices] IUserDeleteById service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(id, ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                ServiceSuccessResponse => TypedResults.NoContent()
            };
        }

        /// <summary>Called by the Gateway at sign-in, with the token of the user.</summary>
        public static async Task<IResult> Sync(
            ClaimsPrincipal user,
            [FromServices] IUserSync service,
            CancellationToken ct = default)
        {
            if (user.FindFirstValue(JwtRegisteredClaimNames.Sub) is not { } authId)
                return TypedResults.Unauthorized();

            var result = await service.ExecuteAsync(
                new IUserSync.Request(
                    authId,
                    user.FindFirstValue(JwtRegisteredClaimNames.PreferredUsername) ?? authId,
                    user.FindFirstValue(JwtRegisteredClaimNames.Email) ?? string.Empty),
                ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                ServiceSuccessResponse => TypedResults.NoContent()
            };
        }
    }
}

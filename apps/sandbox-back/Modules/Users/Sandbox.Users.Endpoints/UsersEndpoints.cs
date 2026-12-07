using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Errors;
using MGremy.Platform.AspNetCore.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Sandbox.Common;
using Sandbox.Common.Http;
using Sandbox.Users.Abstractions;
using Sandbox.Users.Contracts;
using System.Security.Claims;

namespace Sandbox.Users.Endpoints;

public static class UsersEndpoints
{
    extension(ModuleEndpointRouteBuilder endpoints)
    {
        public void MapUsersEndpoints()
        {
            var api = endpoints.MapGroup(string.Empty).HasApiVersion(1.0);

            api.MapPost("/sync", SyncAsync).Produces(StatusCodes.Status204NoContent);
            api.MapGet("/me", GetMeAsync).Produces<UserApiResponse>();
            api.MapMethods(string.Empty, ["QUERY"], ListAsync)
                .RequirePermission(UsersPermissions.Read)
                .Produces<PaginationResponse<UserApiResponse>>();
            api.MapGet("/{id:guid}", GetAsync).RequirePermission(UsersPermissions.Read).Produces<UserApiResponse>();
            api.MapPut("/{id:guid}", UpdateAsync).RequirePermission(UsersPermissions.Write).Produces<UserApiResponse>();
            api.MapDelete("/{id:guid}", DeleteAsync)
                .RequirePermission(UsersPermissions.Write)
                .Produces(StatusCodes.Status204NoContent);
        }
    }

    /// <summary>Creates the user of the token at their first sign-in. Called by the Gateway.</summary>
    private static async Task<IResult> SyncAsync(ClaimsPrincipal principal, IUserSync service, CancellationToken ct)
    {
        if (principal.FindFirstValue("sub") is not { } authId) return TypedResults.Unauthorized();

        var userName = principal.FindFirstValue("preferred_username") ?? authId;
        var email = principal.FindFirstValue("email") ?? string.Empty;

        return await service.ExecuteAsync(new IUserSync.Request(authId, userName, email), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            ServiceSuccessResponse => TypedResults.NoContent(),
        };
    }

    private static async Task<IResult> GetMeAsync(ICurrentUser user, IUserGetById service, CancellationToken ct)
    {
        return await user.GetIdAsync(ct) is { } id
            ? await GetAsync(id, service, ct)
            : ServiceErrorResponse.NotFound(UsersErrors.NotFound).ToProblem();
    }

    private static async Task<IResult> ListAsync(PaginationApiRequest request, IUserList service, CancellationToken ct)
    {
        return await service.ExecuteAsync(request.ToServiceRequest(), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            PaginationResponse<UserServiceResponse> page => TypedResults.Ok(page.Select(UserApiResponse.From)),
        };
    }

    private static async Task<IResult> GetAsync(Guid id, IUserGetById service, CancellationToken ct)
    {
        return await service.ExecuteAsync(id, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            UserServiceResponse user => TypedResults.Ok(UserApiResponse.From(user)),
        };
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UserUpdateApiRequest request,
        IUserUpdate service,
        CancellationToken ct)
    {
        return await service.ExecuteAsync(
            new IUserUpdate.Request(id, request.UserName, request.Email, request.Version),
            ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            UserServiceResponse user => TypedResults.Ok(UserApiResponse.From(user)),
        };
    }

    private static async Task<IResult> DeleteAsync(Guid id, IUserDelete service, CancellationToken ct)
    {
        return await service.ExecuteAsync(id, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            ServiceSuccessResponse => TypedResults.NoContent(),
        };
    }
}

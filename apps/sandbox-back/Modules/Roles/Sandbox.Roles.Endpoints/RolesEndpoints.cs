using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Errors;
using MGremy.Platform.AspNetCore.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Sandbox.Common;
using Sandbox.Common.Http;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;

namespace Sandbox.Roles.Endpoints;

public static class RolesEndpoints
{
    extension(ModuleEndpointRouteBuilder endpoints)
    {
        public void MapRolesEndpoints()
        {
            var api = endpoints.MapGroup(string.Empty).HasApiVersion(1.0);

            api.MapGet("/me/permissions", GetMyPermissionsAsync);
            api.MapMethods(string.Empty, ["QUERY"], ListAsync)
                .RequirePermission(RolesPermissions.Read)
                .Produces<PaginationResponse<RoleApiResponse>>();
            api.MapPost(string.Empty, CreateAsync)
                .RequirePermission(RolesPermissions.Write)
                .Produces<RoleApiResponse>(StatusCodes.Status201Created);
            api.MapGet("/{id:guid}", GetAsync).RequirePermission(RolesPermissions.Read).Produces<RoleApiResponse>();
            api.MapPut("/{id:guid}", UpdateAsync).RequirePermission(RolesPermissions.Write).Produces<RoleApiResponse>();
            api.MapDelete("/{id:guid}", DeleteAsync)
                .RequirePermission(RolesPermissions.Write)
                .Produces(StatusCodes.Status204NoContent);

            api.MapGet("/{id:guid}/permissions", ListPermissionsAsync)
                .RequirePermission(RolesPermissions.Read)
                .Produces<RolePermissionApiResponse[]>();
            api.MapPut("/{id:guid}/permissions/{key}", SetPermissionAsync)
                .RequirePermission(RolesPermissions.Write)
                .Produces(StatusCodes.Status204NoContent);
            api.MapPut("/{id:guid}/inclusions/{includedId:guid}", SetInclusionAsync)
                .RequirePermission(RolesPermissions.Write)
                .Produces(StatusCodes.Status204NoContent);

            api.MapGet("/users/{userId:guid}", ListByUserAsync)
                .RequirePermission(RolesPermissions.Read)
                .Produces<RoleApiResponse[]>();
            api.MapPut("/{id:guid}/users/{userId:guid}", SetUserAsync)
                .RequirePermission(RolesPermissions.Write)
                .Produces(StatusCodes.Status204NoContent);
        }
    }

    private static async Task<IEnumerable<string>> GetMyPermissionsAsync(ICurrentUser user, CancellationToken ct)
    {
        return await user.GetPermissionsAsync(ct);
    }

    private static async Task<IResult> ListAsync(PaginationApiRequest request, IRoleList service, CancellationToken ct)
    {
        return await service.ExecuteAsync(request.ToServiceRequest(), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            PaginationResponse<RoleServiceResponse> page => TypedResults.Ok(page.Select(RoleApiResponse.From)),
        };
    }

    private static async Task<IResult> CreateAsync(RoleCreateApiRequest request, IRoleCreate service, CancellationToken ct)
    {
        return await service.ExecuteAsync(request.Name, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            RoleServiceResponse role => TypedResults.Created($"/roles/{role.Id}", RoleApiResponse.From(role)),
        };
    }

    private static async Task<IResult> GetAsync(Guid id, IRoleGetById service, CancellationToken ct)
    {
        return await service.ExecuteAsync(id, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            RoleServiceResponse role => TypedResults.Ok(RoleApiResponse.From(role)),
        };
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        RoleUpdateApiRequest request,
        IRoleUpdate service,
        CancellationToken ct)
    {
        return await service.ExecuteAsync(new IRoleUpdate.Request(id, request.Name, request.Version), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            RoleServiceResponse role => TypedResults.Ok(RoleApiResponse.From(role)),
        };
    }

    private static async Task<IResult> DeleteAsync(Guid id, IRoleDelete service, CancellationToken ct)
    {
        return await service.ExecuteAsync(id, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            ServiceSuccessResponse => TypedResults.NoContent(),
        };
    }

    /// <param name="all">Adds the granted permissions of the inactive modules.</param>
    private static async Task<IResult> ListPermissionsAsync(
        Guid id,
        IRolePermissionList service,
        CancellationToken ct,
        bool all = false)
    {
        return await service.ExecuteAsync(new IRolePermissionList.Request(id, all), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            RolePermissionServiceResponse[] items => TypedResults.Ok(items.Select(RolePermissionApiResponse.From)),
        };
    }

    private static async Task<IResult> SetPermissionAsync(
        Guid id,
        string key,
        GrantedApiRequest request,
        IRolePermissionSet service,
        CancellationToken ct)
    {
        return await service.ExecuteAsync(new IRolePermissionSet.Request(id, key, request.Granted), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            ServiceSuccessResponse => TypedResults.NoContent(),
        };
    }

    private static async Task<IResult> SetInclusionAsync(
        Guid id,
        Guid includedId,
        GrantedApiRequest request,
        IRoleInclusionSet service,
        CancellationToken ct)
    {
        return await service.ExecuteAsync(new IRoleInclusionSet.Request(id, includedId, request.Granted), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            ServiceSuccessResponse => TypedResults.NoContent(),
        };
    }

    private static async Task<IResult> ListByUserAsync(Guid userId, IRoleListByUser service, CancellationToken ct)
    {
        return await service.ExecuteAsync(userId, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            RoleServiceResponse[] items => TypedResults.Ok(items.Select(RoleApiResponse.From)),
        };
    }

    private static async Task<IResult> SetUserAsync(
        Guid id,
        Guid userId,
        GrantedApiRequest request,
        IUserRoleSet service,
        CancellationToken ct)
    {
        return await service.ExecuteAsync(new IUserRoleSet.Request(userId, id, request.Granted), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            ServiceSuccessResponse => TypedResults.NoContent(),
        };
    }
}

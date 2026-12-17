using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Authorization.Extensions;
using MGremy.Platform.AspNetCore.Errors.Extensions;
using MGremy.Platform.AspNetCore.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using MyApp.Host.Api.Contracts.Requests;
using MyApp.Host.Api.Contracts.Responses;
using MyApp.Modules.Roles.Abstractions.Responses;
using MyApp.Modules.Roles.Abstractions.Services;
using MyApp.Modules.Roles.Contracts;
using MyApp.Modules.Roles.Endpoints.Requests;
using MyApp.Modules.Roles.Endpoints.Responses;
using MyApp.Services.Abstractions.Responses;

namespace MyApp.Modules.Roles.Endpoints.Endpoints;

internal static class RoleEndpoint
{
    extension(ModuleEndpointRouteBuilder builder)
    {
        public void MapRoleV1()
        {
            var api = builder.MapGroup(string.Empty)
                .HasApiVersion(1.0);

            api.MapMethods(string.Empty, ["QUERY"], V1.Get)
                .Produces<PaginationApiResponse<RoleApiResponse>>()
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .RequirePermission(RolesPermissions.Read);

            api.MapGet("search", V1.Search)
                .Produces<IEnumerable<SearchItemApiResponse>>()
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .RequirePermission(RolesPermissions.Read);

            api.MapGet("me/permissions", V1.GetMyPermissions)
                .Produces<IEnumerable<string>>();

            api.MapGet("{id:guid}", V1.GetById)
                .Produces<RoleApiResponse>()
                .ProducesProblem(StatusCodes.Status404NotFound)
                .RequirePermission(RolesPermissions.Read);

            api.MapPost(string.Empty, V1.Create)
                .Produces<RoleApiResponse>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequirePermission(RolesPermissions.Write);

            api.MapPut("{id:guid}", V1.Update)
                .Produces<RoleApiResponse>()
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequirePermission(RolesPermissions.Write);

            api.MapDelete("{id:guid}", V1.DeleteById)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequirePermission(RolesPermissions.Write);

            api.MapGet("{id:guid}/permissions", V1.GetPermissions)
                .Produces<IEnumerable<RolePermissionApiResponse>>()
                .ProducesProblem(StatusCodes.Status404NotFound)
                .RequirePermission(RolesPermissions.Read);

            api.MapPut("{id:guid}/permissions/{key}", V1.SetPermission)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequirePermission(RolesPermissions.Write);

            api.MapPut("{id:guid}/inclusions/{includedId:guid}", V1.SetInclusion)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequirePermission(RolesPermissions.Write);

            api.MapPut("{id:guid}/users/{userId:guid}", V1.SetUser)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequirePermission(RolesPermissions.Write);
        }
    }

    private static class V1
    {
        public static async Task<IResult> Get(
            [FromBody] PaginationApiRequest req,
            [FromServices] IRoleGet service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(req.ToServiceRequest(), ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                PaginationServiceResponse<RoleServiceResponse> response => TypedResults.Ok(
                    new PaginationApiResponse<RoleApiResponse>(response)
                    {
                        Data = response.Data.Select(x => new RoleApiResponse(x))
                    })
            };
        }

        public static async Task<IResult> Search(
            [AsParameters] SearchApiRequest req,
            [FromServices] IRoleSearch service,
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

        public static async Task<IResult> GetMyPermissions(
            [FromServices] ICurrentUser currentUser,
            CancellationToken ct = default)
        {
            return TypedResults.Ok<IEnumerable<string>>(await currentUser.GetPermissionsAsync(ct));
        }

        public static async Task<IResult> GetById(
            [FromRoute] Guid id,
            [FromServices] IRoleGetById service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(id, ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                RoleServiceResponse response => TypedResults.Ok(new RoleApiResponse(response))
            };
        }

        public static async Task<IResult> Create(
            [FromBody] RoleCreateApiRequest req,
            [FromServices] IRoleCreate service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(req.ToServiceRequest(), ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                RoleServiceResponse response => TypedResults.Created(
                    $"/{RolesModule.Id}/{response.Id}",
                    new RoleApiResponse(response))
            };
        }

        public static async Task<IResult> Update(
            [FromRoute] Guid id,
            [FromBody] RoleUpdateApiRequest req,
            [FromServices] IRoleUpdate service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(req.ToServiceRequest(id), ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                RoleServiceResponse response => TypedResults.Ok(new RoleApiResponse(response))
            };
        }

        public static async Task<IResult> DeleteById(
            [FromRoute] Guid id,
            [FromServices] IRoleDeleteById service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(id, ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                ServiceSuccessResponse => TypedResults.NoContent()
            };
        }

        public static async Task<IResult> GetPermissions(
            [FromRoute] Guid id,
            [FromServices] IRoleGetPermissions service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(id, ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                IRoleGetPermissions.Response[] response => TypedResults.Ok(
                    response.Select(x => new RolePermissionApiResponse(x)))
            };
        }

        public static async Task<IResult> SetPermission(
            [FromRoute] Guid id,
            [FromRoute] string key,
            [FromBody] GrantedApiRequest req,
            [FromServices] IRoleSetPermission service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(new IRoleSetPermission.Request(id, key, req.Granted), ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                ServiceSuccessResponse => TypedResults.NoContent()
            };
        }

        public static async Task<IResult> SetInclusion(
            [FromRoute] Guid id,
            [FromRoute] Guid includedId,
            [FromBody] GrantedApiRequest req,
            [FromServices] IRoleSetInclusion service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(new IRoleSetInclusion.Request(id, includedId, req.Granted), ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                ServiceSuccessResponse => TypedResults.NoContent()
            };
        }

        public static async Task<IResult> SetUser(
            [FromRoute] Guid id,
            [FromRoute] Guid userId,
            [FromBody] GrantedApiRequest req,
            [FromServices] IRoleSetUser service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(new IRoleSetUser.Request(id, userId, req.Granted), ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                ServiceSuccessResponse => TypedResults.NoContent()
            };
        }
    }
}

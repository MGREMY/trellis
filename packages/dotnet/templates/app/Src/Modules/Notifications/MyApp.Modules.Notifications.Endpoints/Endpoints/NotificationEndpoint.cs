using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Errors.Extensions;
using MGremy.Platform.AspNetCore.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using MyApp.Modules.Notifications.Abstractions.Responses;
using MyApp.Modules.Notifications.Abstractions.Services;
using MyApp.Modules.Notifications.Endpoints.Hubs;
using MyApp.Modules.Notifications.Endpoints.Responses;

namespace MyApp.Modules.Notifications.Endpoints.Endpoints;

internal static class NotificationEndpoint
{
    extension(ModuleEndpointRouteBuilder builder)
    {
        public void MapNotificationV1()
        {
            var api = builder.MapGroup(string.Empty)
                .HasApiVersion(1.0);

            api.MapGet(string.Empty, V1.Get)
                .Produces<IEnumerable<NotificationApiResponse>>()
                .ProducesProblem(StatusCodes.Status403Forbidden);

            api.MapPut("{id:guid}/read", V1.MarkRead)
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound);

            api.MapHub<NotificationHub>("hub", options =>
            {
                // The only transport that always stays on the same API
                options.Transports = HttpTransportType.WebSockets;
                // The front connects again, with the token refreshed by the Gateway
                options.CloseOnAuthenticationExpiration = true;
            });
        }
    }

    private static class V1
    {
        private const int MaxNotifications = 50;

        public static async Task<IResult> Get(
            [FromServices] INotificationGet service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(new INotificationGet.Request(MaxNotifications), ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                NotificationServiceResponse[] response => TypedResults.Ok(
                    response.Select(x => new NotificationApiResponse(x)))
            };
        }

        public static async Task<IResult> MarkRead(
            [FromRoute] Guid id,
            [FromServices] INotificationMarkRead service,
            CancellationToken ct = default)
        {
            var result = await service.ExecuteAsync(id, ct);

            return result switch
            {
                ServiceErrorResponse error => error.ToProblem(),
                ServiceSuccessResponse => TypedResults.NoContent()
            };
        }
    }
}

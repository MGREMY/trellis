using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Errors;
using MGremy.Platform.AspNetCore.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Notifications.Abstractions;
using Sandbox.Notifications.Contracts;

namespace Sandbox.Notifications.Endpoints;

public static class NotificationsEndpoints
{
    /// <summary>How many notifications the list gives, the most recent ones.</summary>
    private const int ListLimit = 50;

    extension(IServiceCollection services)
    {
        /// <summary>Registers what pushes the notifications to the browsers connected to this API.</summary>
        public IServiceCollection AddNotificationsHub()
        {
            services.AddSignalR();

            return services.AddHostedService<NotificationRelay>();
        }
    }

    extension(ModuleEndpointRouteBuilder endpoints)
    {
        public void MapNotificationsEndpoints()
        {
            var api = endpoints.MapGroup(string.Empty).HasApiVersion(1.0);

            api.MapGet(string.Empty, ListAsync).Produces<NotificationApiResponse[]>();
            api.MapPut("/{id:guid}/read", MarkReadAsync).Produces(StatusCodes.Status204NoContent);

            api.MapHub<NotificationHub>("/hub", options =>
            {
                // The only transport that needs no session affinity when there are several APIs
                options.Transports = HttpTransportType.WebSockets;
                // The client connects again, with the token renewed by the Gateway
                options.CloseOnAuthenticationExpiration = true;
            });
        }
    }

    private static async Task<IResult> ListAsync(INotificationList service, CancellationToken ct)
    {
        return await service.ExecuteAsync(new INotificationList.Request(ListLimit), ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            NotificationServiceResponse[] items => TypedResults.Ok(items.Select(NotificationApiResponse.From)),
        };
    }

    private static async Task<IResult> MarkReadAsync(Guid id, INotificationMarkRead service, CancellationToken ct)
    {
        return await service.ExecuteAsync(id, ct) switch
        {
            ServiceErrorResponse error => error.ToProblem(),
            ServiceSuccessResponse => TypedResults.NoContent(),
        };
    }
}

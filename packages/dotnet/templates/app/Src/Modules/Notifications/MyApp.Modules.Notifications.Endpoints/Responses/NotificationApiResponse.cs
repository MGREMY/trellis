using System.Text.Json;
using MyApp.Modules.Notifications.Abstractions.Responses;

namespace MyApp.Modules.Notifications.Endpoints.Responses;

/// <param name="Module">Id of the module that published it.</param>
/// <param name="Type">Kind of notification inside the module, in kebab-case.</param>
/// <param name="Payload">The data of the notification, whose shape depends on the module and the type.</param>
/// <param name="Persistent"><c>false</c> for a technical event: pushed once, never in the list.</param>
public sealed record NotificationApiResponse(
    Guid Id,
    string Module,
    string Type,
    JsonElement Payload,
    DateTimeOffset CreatedAt,
    bool Persistent,
    bool IsRead)
{
    public NotificationApiResponse(NotificationServiceResponse value)
        : this(value.Id, value.Module, value.Type, value.Payload, value.CreatedAt, value.Persistent, value.IsRead)
    {
    }
}

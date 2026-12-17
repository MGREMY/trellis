namespace MyApp.Modules.Notifications.Contracts;

public static class NotificationsErrors
{
    public const string NotFound = $"{NotificationsModule.Id}.not_found";
    public const string UserRequired = $"{NotificationsModule.Id}.user_required";
}

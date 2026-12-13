using System.Net;

namespace Sandbox.Host.Gateway.Services;

public sealed partial class UserSyncService
{
    [LoggerMessage(LogLevel.Error, "user sync unreachable, login refused")]
    partial void LogSyncUserUnreachableLoginRefused(Exception httpRequestException);

    [LoggerMessage(LogLevel.Information, "user sync refused the login: {StatusCode}")]
    partial void LogSyncUserRefusedTheLoginAsForbidden(HttpStatusCode statusCode);

    [LoggerMessage(LogLevel.Error, "user sync refused the login: {StatusCode}")]
    partial void LogSyncUserRefusedTheLoginNotAsForbidden(HttpStatusCode statusCode);
}

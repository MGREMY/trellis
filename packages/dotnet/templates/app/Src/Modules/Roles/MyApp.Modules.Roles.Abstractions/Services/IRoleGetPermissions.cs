using MGremy.Platform.Abstractions.Services;

namespace MyApp.Modules.Roles.Abstractions.Services;

/// <summary>Every permission of the active modules, granted or not by the role itself.</summary>
public interface IRoleGetPermissions : IServiceAsync<Guid, IRoleGetPermissions.Response[]>
{
    public sealed record Response(string Key, bool Granted);
}

using MGremy.Platform.Abstractions.Services;

namespace MyApp.Modules.Roles.Abstractions.Services;

/// <summary>Whether nobody else has the superadmin role.</summary>
public interface IUserIsLastSuperadmin : IServiceAsync<Guid, bool>;

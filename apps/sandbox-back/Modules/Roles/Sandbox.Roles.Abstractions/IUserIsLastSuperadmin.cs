using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Roles.Abstractions;

public interface IUserIsLastSuperadmin : IServiceAsync<Guid, bool>;

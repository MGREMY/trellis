using MGremy.Platform.Abstractions.Services;

namespace MyApp.Modules.Users.Abstractions.Services;

public interface IUserDeleteById : IServiceAsync<Guid>;

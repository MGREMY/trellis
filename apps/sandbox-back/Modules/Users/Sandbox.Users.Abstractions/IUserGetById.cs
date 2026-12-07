using MGremy.Platform.Abstractions.Services;

namespace Sandbox.Users.Abstractions;

public interface IUserGetById : IServiceAsync<Guid, UserServiceResponse>;

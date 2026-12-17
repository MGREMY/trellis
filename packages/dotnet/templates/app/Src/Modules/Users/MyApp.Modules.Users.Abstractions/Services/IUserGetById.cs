using MGremy.Platform.Abstractions.Services;
using MyApp.Modules.Users.Abstractions.Responses;

namespace MyApp.Modules.Users.Abstractions.Services;

public interface IUserGetById : IServiceAsync<Guid, UserServiceResponse>;

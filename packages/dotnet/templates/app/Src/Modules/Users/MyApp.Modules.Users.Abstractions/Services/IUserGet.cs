using MGremy.Platform.Abstractions.Services;
using MyApp.Modules.Users.Abstractions.Responses;
using MyApp.Services.Abstractions.Requests;
using MyApp.Services.Abstractions.Responses;

namespace MyApp.Modules.Users.Abstractions.Services;

public interface IUserGet : IServiceAsync<PaginationServiceRequest, PaginationServiceResponse<UserServiceResponse>>;

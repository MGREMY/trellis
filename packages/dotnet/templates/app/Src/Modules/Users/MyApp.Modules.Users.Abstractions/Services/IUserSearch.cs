using MGremy.Platform.Abstractions.Services;
using MyApp.Services.Abstractions.Requests;
using MyApp.Services.Abstractions.Responses;

namespace MyApp.Modules.Users.Abstractions.Services;

public interface IUserSearch : IServiceAsync<SearchServiceRequest, SearchItemServiceResponse[]>;

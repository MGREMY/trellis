using MGremy.Platform.Abstractions.Services;
using MyApp.Services.Abstractions.Requests;
using MyApp.Services.Abstractions.Responses;

namespace MyApp.Modules.Roles.Abstractions.Services;

public interface IRoleSearch : IServiceAsync<SearchServiceRequest, SearchItemServiceResponse[]>;

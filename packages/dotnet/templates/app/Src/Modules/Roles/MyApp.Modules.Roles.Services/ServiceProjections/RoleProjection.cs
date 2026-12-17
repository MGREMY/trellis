using System.Linq.Expressions;
using MyApp.Domain.Models.Models;
using MyApp.Modules.Roles.Abstractions.Responses;
using MyApp.Services.Abstractions.Responses;

namespace MyApp.Modules.Roles.Services.ServiceProjections;

internal static class RoleProjection
{
    internal static readonly Expression<Func<Role, RoleServiceResponse>> ToRoleServiceResponse = role =>
        new RoleServiceResponse
        {
            Id = role.Id,
            Name = role.Name,
            IsSystem = role.IsSystem,
            IncludedRoleIds = role.Inclusions.Select(x => x.IncludedRoleId).ToArray(),
            Version = role.Version
        };

    internal static readonly Func<Role, RoleServiceResponse> ToRoleServiceResponseFunc =
        ToRoleServiceResponse.Compile();

    internal static readonly Expression<Func<Role, SearchItemServiceResponse>> ToSearchItemServiceResponse = role =>
        new SearchItemServiceResponse
        {
            Id = role.Id,
            Title = role.Name
        };
}

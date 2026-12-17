using FluentValidation;
using MyApp.Modules.Roles.Abstractions.Services;

namespace MyApp.Modules.Roles.Endpoints.Requests;

/// <param name="Version">The version read with the role: the update is refused when the role changed since.</param>
public sealed record RoleUpdateApiRequest(string Name, uint Version)
{
    public IRoleUpdate.Request ToServiceRequest(Guid id)
    {
        return new IRoleUpdate.Request(id, Name, Version);
    }

    public sealed class Validator : AbstractValidator<RoleUpdateApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        }
    }
}

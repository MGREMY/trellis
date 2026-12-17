using FluentValidation;
using MyApp.Modules.Roles.Abstractions.Services;

namespace MyApp.Modules.Roles.Endpoints.Requests;

public sealed record RoleCreateApiRequest(string Name)
{
    public IRoleCreate.Request ToServiceRequest()
    {
        return new IRoleCreate.Request(Name);
    }

    public sealed class Validator : AbstractValidator<RoleCreateApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        }
    }
}

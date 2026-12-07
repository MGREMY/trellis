using FluentValidation;

namespace Sandbox.Roles.Endpoints;

public sealed record RoleCreateApiRequest(string Name)
{
    internal sealed class Validator : AbstractValidator<RoleCreateApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        }
    }
}

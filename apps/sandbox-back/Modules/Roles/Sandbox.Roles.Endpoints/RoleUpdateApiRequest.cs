using FluentValidation;

namespace Sandbox.Roles.Endpoints;

/// <param name="Version">The version that was read: the update is refused when the role changed since.</param>
public sealed record RoleUpdateApiRequest(string Name, uint Version)
{
    internal sealed class Validator : AbstractValidator<RoleUpdateApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        }
    }
}

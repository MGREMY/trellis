using FluentValidation;

namespace Sandbox.Users.Endpoints;

/// <param name="Version">The version that was read: the update is refused when the user changed since.</param>
public sealed record UserUpdateApiRequest(string UserName, string Email, uint Version)
{
    internal sealed class Validator : AbstractValidator<UserUpdateApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.UserName).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        }
    }
}

using FluentValidation;

namespace Sandbox.Posts.Endpoints;

public sealed record PostCreateApiRequest(Guid BlogId, string Title)
{
    internal sealed class Validator : AbstractValidator<PostCreateApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.BlogId).NotEmpty();
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        }
    }
}

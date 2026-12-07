using FluentValidation;

namespace Sandbox.Blogs.Endpoints;

/// <summary>A blog to create or to update.</summary>
public sealed record BlogApiRequest(string Name, string? Description)
{
    internal sealed class Validator : AbstractValidator<BlogApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        }
    }
}

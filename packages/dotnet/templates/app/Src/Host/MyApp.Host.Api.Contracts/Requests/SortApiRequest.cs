using FluentValidation;
using MyApp.Services.Abstractions.Requests;

namespace MyApp.Host.Api.Contracts.Requests;

public sealed record SortApiRequest(string PropertyName, bool IsDescending)
{
    public SortServiceRequest ToServiceRequest()
    {
        return new SortServiceRequest(PropertyName, IsDescending);
    }

    public sealed class Validator : AbstractValidator<SortApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.PropertyName).NotEmpty();
        }
    }
}

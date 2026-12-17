using FluentValidation;
using MyApp.Services.Abstractions.Requests;

namespace MyApp.Host.Api.Contracts.Requests;

/// <summary>Query string of the search of a module: <c>?q=text&amp;take=5</c>.</summary>
public sealed record SearchApiRequest(string Q, int Take = 5)
{
    public SearchServiceRequest ToServiceRequest()
    {
        return new SearchServiceRequest(Q, Take);
    }

    public sealed class Validator : AbstractValidator<SearchApiRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Q).NotEmpty();
            RuleFor(x => x.Take).InclusiveBetween(1, 50);
        }
    }
}

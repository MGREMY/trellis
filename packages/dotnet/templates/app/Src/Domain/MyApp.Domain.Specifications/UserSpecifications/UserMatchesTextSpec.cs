using System.Linq.Expressions;
using MGremy.Specifications;
using MyApp.Domain.Models.Models;

namespace MyApp.Domain.Specifications.UserSpecifications;

/// <summary>The user name or the email contains the text, whatever the case.</summary>
public sealed class UserMatchesTextSpec : ISpecification<User>
{
    private readonly string _text;

    public Expression<Func<User, bool>> Criteria =>
        x => x.UserName.ToLower().Contains(_text) || x.Email.ToLower().Contains(_text);

    public UserMatchesTextSpec(string text)
    {
        _text = text.ToLowerInvariant();
    }
}

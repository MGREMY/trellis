---
name: Specifications
order: 9
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/dotnet/MGremy.Specifications'
---

# Specifications

**MGremy.Specifications** names the conditions of your queries and combines them. A condition stays
an expression tree, so EF Core translates it to SQL. The package has no dependency and works alone.

## Declaring a specification

A specification implements `ISpecification<T>`: one condition, in `Criteria`.

```csharp
using System.Linq.Expressions;
using MGremy.Specifications;

public sealed class BlogIsArchivedSpec : ISpecification<Blog>
{
    public Expression<Func<Blog, bool>> Criteria => x => x.IsArchived;
}

public sealed class BlogTitleContainsSpec : ISpecification<Blog>
{
    private readonly string _text;

    public BlogTitleContainsSpec(string text)
    {
        _text = text;
    }

    public Expression<Func<Blog, bool>> Criteria => x => x.Title.Contains(_text);
}

public sealed class BlogHasTagSpec : ISpecification<Blog>
{
    private readonly string _name;

    public BlogHasTagSpec(string name)
    {
        _name = name;
    }

    public Expression<Func<Blog, bool>> Criteria => x => x.Tags.Any(tag => tag.Name == _name);
}
```

## Using it

`Spec` filters any `IQueryable`, and the other operators follow it:

```csharp
using MGremy.Specifications.Extensions;

var spec = new BlogTitleContainsSpec(text)
    .Or(new BlogHasTagSpec(text))
    .And(new BlogIsArchivedSpec().Not());

var blogs = await db.Blogs
    .AsNoTracking()
    .Spec(spec)
    .OrderBy(x => x.Title)
    .Select(x => new BlogModel(x.Id, x.Title))
    .ToListAsync(ct);
```

| Method             | Gives                               |
| ------------------ | ----------------------------------- |
| `query.Spec(spec)` | The query filtered by the condition |
| `a.And(b)`         | Both conditions                     |
| `a.Or(b)`          | One of the conditions               |
| `a.Not()`          | The opposite condition              |

These methods are in `MGremy.Specifications.Extensions`. The combinations are new specifications:
the originals do not change and can be used again.

## Grouping

The methods apply from left to right, without the priority of `&&` over `||`: `a.Or(b).And(c)` is
`(a || b) && c`. `Not()` applies to the whole specification it is called on:

```csharp
var neither = a.Or(b).Not();      // NOT (a OR b)
var onlyA = a.And(b.Not());       // a AND NOT b
```

## In memory

`Criteria` is an expression: compile it to test an object.

```csharp
var isArchived = new BlogIsArchivedSpec().Criteria.Compile();

return isArchived(blog);
```

Compiling has a cost: keep the result when you use it many times.

## Limits

- The condition must be one that your query provider translates: EF Core throws otherwise.
- A specification only filters. The sorting, the pagination and the projection stay in the query.
- `Criteria` can be read several times while specifications are combined: it must always give the
  same condition.

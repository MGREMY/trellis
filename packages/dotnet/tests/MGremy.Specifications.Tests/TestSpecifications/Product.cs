using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace MGremy.Specifications.Tests.TestSpecifications;

/// <summary>Entity of <see cref="ProductDbContext"/>, used to check the SQL translation of composed specifications.</summary>
public sealed class Product
{
    public Guid Id { get; set; }
    public required string Code { get; set; }
}

public sealed class ProductHasIdSpec : ISpecification<Product>
{
    private readonly Guid _id;

    public ProductHasIdSpec(Guid id)
    {
        _id = id;
    }

    public Expression<Func<Product, bool>> Criteria => x => x.Id == _id;
}

public sealed class ProductHasCodeSpec : ISpecification<Product>
{
    private readonly string _code;

    public ProductHasCodeSpec(string code)
    {
        _code = code;
    }

    public Expression<Func<Product, bool>> Criteria => x => x.Code == _code;
}

/// <summary>Npgsql model without database: queries are only translated (<c>ToQueryString</c>), never executed.</summary>
public sealed class ProductDbContext() : DbContext(new DbContextOptionsBuilder<ProductDbContext>()
    .UseNpgsql("Host=localhost;Database=unused")
    .Options)
{
    public DbSet<Product> Products => Set<Product>();
}

using Microsoft.EntityFrameworkCore;
using MGremy.Specifications.Extensions;
using MGremy.Specifications.Tests.TestSpecifications;

namespace MGremy.Specifications.Tests.Extensions;

public sealed partial class IQueryableExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static readonly Item[] Items = [new(-2), new(-1), new(1), new(2), new(4)];

        [Fact]
        public void Spec_Specification_FiltersMatchingElements()
        {
            var result = Items.AsQueryable().Spec(new ItemIsPositiveSpec()).ToArray();

            result.Select(x => x.Value).ShouldBe([1, 2, 4]);
        }

        [Fact]
        public void Spec_ComposedSpecificationsOnNpgsql_TranslatesToSql()
        {
            // The model is built by the Npgsql provider and the query translated without opening a connection.
            using var context = new ProductDbContext();
            var spec = new ProductHasIdSpec(Guid.NewGuid())
                .And(new ProductHasCodeSpec("a").Or(new ProductHasCodeSpec("b").Not()))
                .Not();

            var sql = context.Products.Spec(spec).ToQueryString();

            // NOT (id AND (a OR NOT b)), pushed down by EF Core, with SQL parameters.
            sql.ShouldEndWith(
                "WHERE p.\"Id\" <> @_id OR (p.\"Code\" <> @_code AND p.\"Code\" = @_code2)");
        }

        [Fact]
        public void Spec_Chained_AppliesEverySpecification()
        {
            var result = Items.AsQueryable()
                .Spec(new ItemIsPositiveSpec())
                .Spec(new ItemIsEvenSpec())
                .ToArray();

            result.Select(x => x.Value).ShouldBe([2, 4]);
        }
    }
}

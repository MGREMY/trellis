using MGremy.Platform.Tests.Data.Outside;
using MGremy.Platform.Tests.Data.Schemas;
using MGremy.Platform.Tests.Data.Schemas.Blogs;
using MGremy.Platform.Tests.Data.Schemas.Posts;
using MGremy.Platform.Tests.Data.Schemas.Shared;
using MGremy.Platform.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MGremy.Platform.Tests.Data;

public sealed partial class ModuleSchemaExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Integration)]
    [Collection(DatabaseCollection.Name)]
    public sealed class Integration(ContainersFixture containers) : IAsyncLifetime
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private TestDatabase _database = null!;

        public async ValueTask InitializeAsync()
        {
            _database = await TestDatabase.CreateAsync(containers, Ct);
        }

        public ValueTask DisposeAsync()
        {
            return _database.DisposeAsync();
        }

        [Fact]
        public async Task UseModuleSchemas_EntityBelowTheNamespaceOfTheContext_GoesToTheSchemaOfItsFirstSegment()
        {
            await CreateSchemaAsync();

            var tables = await TablesAsync();

            tables.ShouldContain("blogs.blogs");
            tables.ShouldContain("posts.posts");
        }

        [Fact]
        public async Task UseModuleSchemas_SegmentInPascalCase_GoesToTheSnakeCaseSchema()
        {
            await CreateSchemaAsync();

            (await TablesAsync()).ShouldContain("user_groups.groups");
        }

        [Fact]
        public async Task UseModuleSchemas_EntityInANestedNamespace_GoesToTheSchemaOfTheFirstSegment()
        {
            await CreateSchemaAsync();

            (await TablesAsync()).ShouldContain("blogs.comments");
        }

        [Fact]
        public async Task UseModuleSchemas_EntityInTheNamespaceOfTheContext_StaysInTheDefaultSchema()
        {
            await CreateSchemaAsync();

            (await TablesAsync()).ShouldContain("public.settings");
        }

        [Fact]
        public async Task UseModuleSchemas_ExplicitSchema_IsKept()
        {
            await CreateSchemaAsync();

            (await TablesAsync()).ShouldContain("custom.invoices");
        }

        [Fact]
        public async Task UseModuleSchemas_EntityOfAnAssemblyWithoutContext_IsLeftAlone()
        {
            await CreateSchemaAsync();

            (await TablesAsync()).ShouldContain("public.samples");
        }

        [Fact]
        public async Task UseModuleSchemas_OwnedTypeWithItsOwnTable_GoesToTheSchemaOfItsOwner()
        {
            await CreateSchemaAsync();

            var tables = await TablesAsync();

            // Shared is not a module: the namespace of the owned type is not used
            tables.ShouldContain("blogs.blog_tags");
            tables.ShouldNotContain(x => x.StartsWith("shared."));
        }

        [Fact]
        public async Task UseModuleSchemas_OwnedTypeSharingTheTableOfItsOwner_StaysInIt()
        {
            await CreateSchemaAsync();

            var columns = await _database.QueryAsync(
                "SELECT column_name FROM information_schema.columns WHERE table_schema = 'blogs' AND table_name = 'blogs'", Ct);

            columns.ShouldContain("Address_Street");
        }

        [Fact]
        public async Task UseModuleSchemas_ForeignKeyBetweenSchemas_IsEnforcedAndQueryable()
        {
            await CreateSchemaAsync();
            var blogId = Guid.NewGuid();

            await using (var db = CreateContext())
            {
                db.Add(new Blog { Id = blogId });
                db.Add(new Post { Id = Guid.NewGuid(), BlogId = blogId });
                await db.SaveChangesAsync(Ct);
            }

            await using (var db = CreateContext())
            {
                (await db.Set<Post>().Include(x => x.Blog).SingleAsync(Ct)).Blog.ShouldNotBeNull().Id.ShouldBe(blogId);
            }

            await using (var db = CreateContext())
            {
                db.Add(new Post { Id = Guid.NewGuid(), BlogId = Guid.NewGuid() });
                var exception = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
                exception.InnerException.ShouldBeOfType<PostgresException>().SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
            }
        }

        [Fact]
        public void UseModuleSchemas_EntityOutsideTheNamespaceOfTheContext_Throws()
        {
            using var db = new OutsideContext(new DbContextOptionsBuilder<OutsideContext>().UseNpgsql(_database.ConnectionString).Options);

            var exception = Should.Throw<InvalidOperationException>(() => db.Model);

            exception.Message.ShouldContain(nameof(Data.Elsewhere.Stray));
        }

        private async Task CreateSchemaAsync()
        {
            await using var db = CreateContext();
            await db.Database.EnsureCreatedAsync(Ct);
        }

        private SchemaContext CreateContext()
        {
            return new SchemaContext(new DbContextOptionsBuilder<SchemaContext>().UseNpgsql(_database.ConnectionString).Options);
        }

        private async Task<List<string>> TablesAsync()
        {
            return await _database.QueryAsync(
                "SELECT table_schema || '.' || table_name FROM information_schema.tables " +
                "WHERE table_schema NOT IN ('pg_catalog', 'information_schema')", Ct);
        }
    }
}

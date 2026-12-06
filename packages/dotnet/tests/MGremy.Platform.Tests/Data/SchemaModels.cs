using MGremy.Platform.Data;
using MGremy.Platform.TestModules.Samples;
using Microsoft.EntityFrameworkCore;

// Namespaces are the subject of the tests: the context is the root, each segment below it is a module

namespace MGremy.Platform.Tests.Data.Schemas
{
    public sealed class SchemaContext(DbContextOptions<SchemaContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Setting>().ToTable("settings");

            modelBuilder.Entity<Blogs.Blog>(e =>
            {
                e.ToTable("blogs");
                e.OwnsOne(x => x.Address);
                e.OwnsMany(x => x.Tags, t => t.ToTable("blog_tags"));
            });
            modelBuilder.Entity<Blogs.Nested.Comment>().ToTable("comments");

            modelBuilder.Entity<UserGroups.Group>().ToTable("groups");
            modelBuilder.Entity<Posts.Post>().ToTable("posts");
            modelBuilder.Entity<Billing.Invoice>().ToTable("invoices", "custom");

            // Another assembly, which has no DbContext
            modelBuilder.Entity<SampleEntity>().ToTable("samples");

            modelBuilder.UseModuleSchemas();
        }
    }

    public sealed class Setting
    {
        public Guid Id { get; set; }
    }
}

namespace MGremy.Platform.Tests.Data.Schemas.Blogs
{
    public sealed class Blog
    {
        public Guid Id { get; set; }
        public Shared.Address? Address { get; set; }
        public List<Shared.Tag> Tags { get; set; } = [];
    }
}

namespace MGremy.Platform.Tests.Data.Schemas.Blogs.Nested
{
    public sealed class Comment
    {
        public Guid Id { get; set; }
    }
}

namespace MGremy.Platform.Tests.Data.Schemas.UserGroups
{
    public sealed class Group
    {
        public Guid Id { get; set; }
    }
}

namespace MGremy.Platform.Tests.Data.Schemas.Posts
{
    public sealed class Post
    {
        public Guid Id { get; set; }
        public Guid BlogId { get; set; }
        public Blogs.Blog? Blog { get; set; }
    }
}

namespace MGremy.Platform.Tests.Data.Schemas.Billing
{
    public sealed class Invoice
    {
        public Guid Id { get; set; }
    }
}

namespace MGremy.Platform.Tests.Data.Schemas.Shared
{
    // Owned by modules (Blog here), never a module of its own
    public sealed class Address
    {
        public string? Street { get; set; }
    }

    public sealed class Tag
    {
        public string? Name { get; set; }
    }
}

namespace MGremy.Platform.Tests.Data.Outside
{
    public sealed class OutsideContext(DbContextOptions<OutsideContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Elsewhere.Stray>().ToTable("strays");
            modelBuilder.UseModuleSchemas();
        }
    }
}

namespace MGremy.Platform.Tests.Data.Elsewhere
{
    public sealed class Stray
    {
        public Guid Id { get; set; }
    }
}

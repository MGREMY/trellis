---
name: Entity and migration
order: 2
---

# Entity and migration

The entities of every module are in `MyWiki.Domain.Models`, next to the `AppDbContext`. This page
adds the one of the module `Blogs`: a title and a content.

## The entity

> Src/Domain/MyWiki.Domain.Models/Models/Blog.cs

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyWiki.Domain.Models.Models.Interface;

namespace MyWiki.Domain.Models.Models;

[EntityTypeConfiguration<BlogEntityConfiguration, Blog>]
public class Blog : BaseEntity, ICreatedAt, IVersioned
{
    public required string Title { get; set; }
    public required string Content { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public bool HasBeenModified { get; set; }
    public uint Version { get; set; }
}

internal sealed class BlogEntityConfiguration : IEntityTypeConfiguration<Blog>
{
    public void Configure(EntityTypeBuilder<Blog> builder)
    {
        builder
            .ToTable("blog")
            .AddBaseEntity()
            .AddCreatedAt()
            .AddVersion();

        builder
            .Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(200)
            .IsRequired();

        builder
            .Property(x => x.Content)
            .HasColumnName("content")
            .IsRequired();

        builder
            .HasIndex(x => x.Title)
            .IsUnique();
    }
}
```

- The class is not `sealed`, and its navigation properties must be `virtual`: EF Core loads them on
  demand, through a class derived from it.
- The names of the table and of the columns are in snake_case, the table in the singular.
- The configuration is in the same file, and found through the attribute: nothing to register.

## The shared columns

The interfaces of `Models/Interface` add columns that many entities need. Each comes with a method
for the configuration:

| Type             | Method              | Adds                                                                     |
| ---------------- | ------------------- | ------------------------------------------------------------------------ |
| `BaseEntity`     | `AddBaseEntity()`   | `Id`, created by the application when the entity is added to the context |
| `ICreatedAt`     | `AddCreatedAt()`    | `CreatedAt`, `UpdatedAt`, `HasBeenModified`                              |
| `IVersioned`     | `AddVersion()`      | `Version`, to refuse a change made on an old version                     |
| `ISoftDeletable` | `AddSoftDeletion()` | `IsDeleted`, `DeletedAt`, and a filter that hides the deleted rows       |

The dates and the deletion are not set alone. Call `SetCreatedAtData()`, `SetUpdatedAtData()` or
`SetSoftDeletableData()` on the entity before saving it.

## The DbSet

> Src/Domain/MyWiki.Domain.Models/AppDbContext.cs

```csharp
public DbSet<Blog> Blogs => Set<Blog>();
```

## The migration

```bash
dotnet ef migrations add AddBlogs --project Src/Domain/MyWiki.Domain.Migrations --startup-project Src/Host/MyWiki.Host.Migrator --output-dir Migrations
```

The generated file creates the table:

```csharp
migrationBuilder.CreateTable(
    name: "blog",
    columns: table => new
    {
        id = table.Column<Guid>(type: "uuid", nullable: false),
        title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
        content = table.Column<string>(type: "text", nullable: false),
        created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
        updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
        has_been_modified = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
        xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
    },
    constraints: table =>
    {
        table.PrimaryKey("PK_blog", x => x.id);
    });

migrationBuilder.CreateIndex(
    name: "IX_blog_title",
    table: "blog",
    column: "title",
    unique: true);
```

`xmin` is the `Version`: a column that every PostgreSQL table already has, so it is not really
created.

The Migrator applies the migration at the next start of the AppHost. See
[database](/trellis/back/application/database) for the other environments and the SQL scripts.

## Query conditions

A condition used by several services is a specification, in `MyWiki.Domain.Specifications`. The
services of the next page use two:

> Src/Domain/MyWiki.Domain.Specifications/BlogSpecifications/BlogHasIdSpec.cs

```csharp
using System.Linq.Expressions;
using MGremy.Specifications;
using MyWiki.Domain.Models.Models;

namespace MyWiki.Domain.Specifications.BlogSpecifications;

public sealed class BlogHasIdSpec : ISpecification<Blog>
{
    private readonly Guid _id;

    public Expression<Func<Blog, bool>> Criteria => x => x.Id == _id;

    public BlogHasIdSpec(Guid id)
    {
        _id = id;
    }
}
```

> Src/Domain/MyWiki.Domain.Specifications/BlogSpecifications/BlogHasTitleSpec.cs

```csharp
using System.Linq.Expressions;
using MGremy.Specifications;
using MyWiki.Domain.Models.Models;

namespace MyWiki.Domain.Specifications.BlogSpecifications;

public sealed class BlogHasTitleSpec : ISpecification<Blog>
{
    private readonly string _title;

    public Expression<Func<Blog, bool>> Criteria => x => x.Title == _title;

    public BlogHasTitleSpec(string title)
    {
        _title = title;
    }
}
```

They are applied with `.Spec(...)` and combined with `And`, `Or` and `Not`: see
[specifications](/trellis/back/packages/specifications).

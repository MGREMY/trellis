using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sandbox.Domain.Common;
using Sandbox.Domain.Posts;

namespace Sandbox.Domain.Blogs;

public class Blog : BaseEntity
{
    public const int NameMaxLength = 50;

    public required string Name { get; set; }

    public string? Description { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The user who created it, null when the system did.</summary>
    public Guid? CreatedBy { get; set; }

    public virtual ICollection<Post> Posts { get; set; } = [];
}

internal sealed class BlogConfiguration : IEntityTypeConfiguration<Blog>
{
    public void Configure(EntityTypeBuilder<Blog> builder)
    {
        builder.ToTable("blog").AddBaseEntity();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(Blog.NameMaxLength);
        builder.Property(x => x.Description).HasColumnName("description");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.CreatedBy).HasColumnName("created_by");
        builder.HasIndex(x => x.Name).IsUnique();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sandbox.Domain.Blogs;
using Sandbox.Domain.Common;

namespace Sandbox.Domain.Posts;

public class Post : BaseEntity
{
    public const int TitleMaxLength = 200;

    public Guid BlogId { get; set; }

    public virtual Blog? Blog { get; set; }

    public required string Title { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Null for a draft.</summary>
    public DateTimeOffset? PublishedAt { get; set; }
}

internal sealed class PostConfiguration : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> builder)
    {
        builder.ToTable("post").AddBaseEntity();
        builder.Property(x => x.BlogId).HasColumnName("blog_id");
        builder.Property(x => x.Title).HasColumnName("title").HasMaxLength(Post.TitleMaxLength);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.PublishedAt).HasColumnName("published_at");
        builder.HasOne(x => x.Blog).WithMany(x => x.Posts).HasForeignKey(x => x.BlogId);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MyApp.Domain.Models.Models.Interface;

public interface ICreatedAt
{
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public bool HasBeenModified { get; set; }
}

public static partial class EntityTypeBuilderExtensions
{
    public static EntityTypeBuilder<T> AddCreatedAt<T>(this EntityTypeBuilder<T> builder)
        where T : class, ICreatedAt
    {
        builder
            .Property(p => p.CreatedAt)
            .HasColumnName("created_at")
            .ValueGeneratedNever()
            .IsRequired();

        builder
            .Property(p => p.UpdatedAt)
            .HasColumnName("updated_at")
            .ValueGeneratedNever()
            .IsRequired(false);

        builder
            .Property(x => x.HasBeenModified)
            .HasColumnName("has_been_modified")
            .HasDefaultValue(false)
            .IsRequired();

        return builder;
    }
}

public static class CreatedAtExtensions
{
    public static T SetCreatedAtData<T>(this T entity) where T : class, ICreatedAt
    {
        entity.CreatedAt = DateTimeOffset.UtcNow;

        return entity;
    }

    public static T SetUpdatedAtData<T>(this T entity) where T : class, ICreatedAt
    {
        entity.UpdatedAt = DateTimeOffset.UtcNow;
        entity.HasBeenModified = true;

        return entity;
    }
}

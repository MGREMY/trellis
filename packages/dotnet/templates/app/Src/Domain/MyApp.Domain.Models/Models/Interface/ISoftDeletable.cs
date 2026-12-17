using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MyApp.Domain.Models.Models.Interface;

public interface ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}

public static partial class EntityTypeBuilderExtensions
{
    public static EntityTypeBuilder<T> AddSoftDeletion<T>(
        this EntityTypeBuilder<T> builder,
        bool withGlobalQueryFilter = true)
        where T : class, ISoftDeletable
    {
        if (withGlobalQueryFilter) builder.HasQueryFilter(ModelConstant.SoftDeletionFilter, p => !p.IsDeleted);

        builder
            .Property(x => x.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false)
            .IsRequired();

        builder
            .Property(x => x.DeletedAt)
            .HasColumnName("deleted_at")
            .IsRequired(false);

        builder.HasIndex(p => p.IsDeleted);

        return builder;
    }
}

public static class SoftDeletableExtensions
{
    public static T SetSoftDeletableData<T>(this T entity) where T : class, ISoftDeletable
    {
        entity.DeletedAt = DateTimeOffset.UtcNow;
        entity.IsDeleted = true;

        return entity;
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace MyApp.Domain.Models.Models.Interface;

public interface IBaseEntity<TKey>
{
    public TKey Id { get; set; }
}

public abstract class BaseEntity : IBaseEntity<Guid>
{
    public Guid Id { get; set; } = Guid.Empty;
}

/// <summary>Gives a new id, ordered by time, to each entity added without one. Works with any database.</summary>
internal sealed class GuidVersion7ValueGenerator : ValueGenerator<Guid>
{
    public override bool GeneratesTemporaryValues => false;

    public override Guid Next(EntityEntry entry)
    {
        return Guid.CreateVersion7();
    }
}

public static partial class EntityTypeBuilderExtensions
{
    public static EntityTypeBuilder<T> AddBaseEntity<T>(this EntityTypeBuilder<T> builder)
        where T : BaseEntity
    {
        builder.HasKey(x => x.Id);

        builder
            .Property(x => x.Id)
            .HasColumnName("id")
            .HasValueGenerator<GuidVersion7ValueGenerator>()
            .IsRequired();

        return builder;
    }
}

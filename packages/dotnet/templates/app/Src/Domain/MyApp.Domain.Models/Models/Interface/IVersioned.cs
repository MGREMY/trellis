using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MyApp.Domain.Models.Models.Interface;

public interface IVersioned
{
    /// <summary>Changed by PostgreSQL at every update: saving an entity read before another change is a conflict.</summary>
    public uint Version { get; set; }
}

public static partial class EntityTypeBuilderExtensions
{
    public static EntityTypeBuilder<T> AddVersion<T>(this EntityTypeBuilder<T> builder)
        where T : class, IVersioned
    {
        // Mapped to xmin, a system column of every PostgreSQL table. Databases have no common version column: this is
        // to change with the database (see the README)
        builder
            .Property(x => x.Version)
            .IsRowVersion();

        return builder;
    }
}

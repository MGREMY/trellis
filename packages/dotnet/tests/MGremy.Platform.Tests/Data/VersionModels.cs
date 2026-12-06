using Microsoft.EntityFrameworkCore;

namespace MGremy.Platform.Tests.Data.Versioning
{
    public sealed class VersionContext(DbContextOptions<VersionContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Counter>(e =>
            {
                e.ToTable("counters");
                e.Property(x => x.Version).IsRowVersion();
            });
        }
    }

    public sealed class Counter
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public uint Version { get; set; }
    }
}

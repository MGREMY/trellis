using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.Models.Models;

namespace MyApp.Domain.Models;

public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RoleInclusion> RoleInclusions => Set<RoleInclusion>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Notification> Notifications => Set<Notification>();

    public AppDbContext()
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // The outbox and the inbox: a message is saved in the same transaction as the data it is about
        modelBuilder.AddMessagingTables();
    }
}

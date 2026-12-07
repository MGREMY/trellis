using MGremy.Platform.Data;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain.Blogs;
using Sandbox.Domain.Notifications;
using Sandbox.Domain.Posts;
using Sandbox.Domain.Roles;
using Sandbox.Domain.Users;

namespace Sandbox.Domain;

/// <summary>
///     Every entity of the application, in one folder for each module. A module only queries its own entities.
/// </summary>
public class AppDbContext : DbContext
{
    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<RoleInclusion> RoleInclusions { get; set; }

    public virtual DbSet<RolePermission> RolePermissions { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Blog> Blogs { get; set; }

    public virtual DbSet<Post> Posts { get; set; }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.UseModuleSchemas();
    }
}

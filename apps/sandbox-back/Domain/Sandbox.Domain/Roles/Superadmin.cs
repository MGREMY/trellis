using Microsoft.EntityFrameworkCore;

namespace Sandbox.Domain.Roles;

/// <summary>The role with every permission, given to the first user.</summary>
public static class Superadmin
{
    public const string RoleName = "superadmin";

    /// <summary>The permission key that stands for all of them.</summary>
    public const string AllPermissions = "*";

    /// <summary>Creates the role when it does not exist.</summary>
    public static async Task EnsureCreatedAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Roles.AnyAsync(x => x.Name == RoleName, ct)) return;

        db.Roles.Add(new Role
        {
            Name = RoleName,
            IsSystem = true,
            Permissions = [new RolePermission { Key = AllPermissions }],
        });
        await db.SaveChangesAsync(ct);
    }
}

using MGremy.Platform.Abstractions.Messaging;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;
using Sandbox.Users.Contracts;

namespace Sandbox.Roles.Consumers;

/// <summary>Makes the first user a superadmin: nobody could give the first role otherwise.</summary>
internal sealed class UserCreatedHandler : IMessageHandler<UserCreated>
{
    private readonly AppDbContext _db;

    public UserCreatedHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task HandleAsync(UserCreated message, CancellationToken ct)
    {
        var role = await _db.Roles.Include(x => x.Users).SingleAsync(x => x.Name == Superadmin.RoleName, ct);
        if (role.Users.Count > 0) return;

        _db.UserRoles.Add(new UserRole { UserId = message.UserId, RoleId = role.Id });
        // Checks the version of the role: of two first users, the second one fails, is tried again and finds the first
        _db.Entry(role).Property(x => x.Name).IsModified = true;
        await _db.SaveChangesAsync(ct);
    }
}

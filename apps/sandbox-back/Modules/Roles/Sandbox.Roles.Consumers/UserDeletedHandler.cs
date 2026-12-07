using MGremy.Platform.Abstractions.Messaging;
using Microsoft.EntityFrameworkCore;
using Sandbox.Domain;
using Sandbox.Domain.Roles;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Contracts;
using Sandbox.Users.Contracts;

namespace Sandbox.Roles.Consumers;

internal sealed class UserDeletedHandler : IMessageHandler<UserDeleted>
{
    private readonly AppDbContext _db;

    public UserDeletedHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task HandleAsync(UserDeleted message, CancellationToken ct)
    {
        await _db.UserRoles.Where(x => x.UserId == message.UserId).ExecuteDeleteAsync(ct);
    }
}

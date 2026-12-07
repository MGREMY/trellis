using MGremy.Platform.Abstractions.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sandbox.Domain;
using Sandbox.Domain.Posts;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Contracts;

namespace Sandbox.Posts.Consumers;

internal sealed class PurgeDraftsHandler : IMessageHandler<PurgeDrafts>
{
    private readonly AppDbContext _db;
    private readonly IOptions<PostsOption> _options;
    private readonly TimeProvider _time;

    public PurgeDraftsHandler(
        AppDbContext db,
        IOptions<PostsOption> options,
        TimeProvider time)
    {
        _db = db;
        _options = options;
        _time = time;
    }

    public async Task HandleAsync(PurgeDrafts message, CancellationToken ct)
    {
        var limit = _time.GetUtcNow() - _options.Value.DraftRetention;
        await _db.Posts.Where(x => x.PublishedAt == null && x.CreatedAt < limit).ExecuteDeleteAsync(ct);
    }
}

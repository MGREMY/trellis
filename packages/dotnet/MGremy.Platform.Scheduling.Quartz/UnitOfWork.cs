using Microsoft.EntityFrameworkCore;

namespace MGremy.Platform.Scheduling.Quartz;

/// <summary>Saves the DbContext of the application, which the job does not know by type.</summary>
internal interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}

internal sealed class UnitOfWork<TDbContext> : IUnitOfWork
    where TDbContext : DbContext
{
    private readonly TDbContext _db;

    public UnitOfWork(TDbContext db)
    {
        _db = db;
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await _db.SaveChangesAsync(ct);
    }
}

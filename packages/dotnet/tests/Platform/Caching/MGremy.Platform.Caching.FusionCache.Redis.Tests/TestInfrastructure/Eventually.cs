namespace MGremy.Platform.Caching.FusionCache.Redis.Tests.TestInfrastructure;

public static class Eventually
{
    /// <summary>
    /// Waits for something that travels through Redis (a removal reaching the memory of another instance) to be true.
    /// </summary>
    public static async Task ShouldBeTrueAsync(Func<Task<bool>> condition, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);

        while (!await condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("The condition was still false after 10 seconds.");

            await Task.Delay(50, ct);
        }
    }
}

using System.Diagnostics;

namespace Sandbox.Modules.Tests.TestInfrastructure;

/// <summary>Waits for what the Worker does after the answer of the API.</summary>
internal static class Eventually
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    public static async Task ShouldAsync(Func<Task> assertion)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
            try
            {
                await assertion();
                return;
            }
            catch (ShouldAssertException) when (elapsed.Elapsed < Timeout)
            {
                await Task.Delay(50);
            }
    }
}

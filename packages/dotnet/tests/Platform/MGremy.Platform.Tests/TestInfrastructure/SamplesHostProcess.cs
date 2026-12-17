using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MGremy.Platform.Tests.TestInfrastructure;

/// <summary>
/// Runs the host of the samples fixture in a fresh process and reports the assemblies of the fixture it loaded. A fresh
/// process is the only way to see what a host loads: in the test process, any earlier test could have loaded them.
/// </summary>
public static class SamplesHostProcess
{
    private const string HostAssembly = "MGremy.Platform.TestModules.Samples.Host.dll";

    public static async Task<string[]> LoadedAssembliesAsync(bool enabled, CancellationToken ct)
    {
        var dotnet = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet"));

        var start = new ProcessStartInfo(dotnet)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = AppContext.BaseDirectory
        };
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, HostAssembly));
        start.ArgumentList.Add($"Modules:Samples:Enabled={enabled}");

        using var process = Process.Start(start) ?? throw new InvalidOperationException("The samples host did not start.");
        var output = process.StandardOutput.ReadToEndAsync(ct);
        var error = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);

        process.ExitCode.ShouldBe(0, await error);

        return (await output).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}

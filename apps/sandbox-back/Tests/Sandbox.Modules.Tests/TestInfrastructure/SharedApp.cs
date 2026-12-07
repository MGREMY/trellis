using Sandbox.Tests.Shared.Containers;

namespace Sandbox.Modules.Tests.TestInfrastructure;

/// <summary>
///     One application for the tests that create what they need and do not count on an empty database. Started by the
///     first of them.
/// </summary>
public sealed class SharedApp : IAsyncDisposable
{
    private readonly Lock _lock = new();
    private Task<(SandboxApp App, TestUser Admin)>? _start;

    /// <summary>Gives the application and its first user, a superadmin.</summary>
    public Task<(SandboxApp App, TestUser Admin)> GetAsync(ContainersFixture containers)
    {
        lock (_lock)
            return _start ??= StartAsync(containers);
    }

    public async ValueTask DisposeAsync()
    {
        if (_start is { IsCompletedSuccessfully: true }) await _start.Result.App.DisposeAsync();
    }

    private static async Task<(SandboxApp App, TestUser Admin)> StartAsync(ContainersFixture containers)
    {
        var app = await SandboxApp.StartAsync(containers);
        var admin = await app.SignInAsync(CancellationToken.None);
        await Eventually.ShouldAsync(async () =>
            (await admin.Client.GetPermissionsAsync(CancellationToken.None)).ShouldNotBeEmpty());

        return (app, admin);
    }
}

using Testcontainers.RabbitMq;

namespace MGremy.Tests.Shared.Containers;

/// <summary>
/// Starts RabbitMQ once for a whole test assembly. Only the projects declaring
/// <c>[assembly: AssemblyFixture(typeof(RabbitMqFixture))]</c> use it.
/// </summary>
/// <remarks>
/// Like <see cref="ContainersFixture"/>, the container is started lazily by <see cref="EnsureStartedAsync"/> and not by
/// xUnit, so a unit-only run (<c>--filter-trait "Category=Unit"</c>) needs no Docker.
/// </remarks>
public sealed class RabbitMqFixture : IAsyncDisposable
{
    /// <summary>Available once <see cref="EnsureStartedAsync"/> has completed.</summary>
    public string ConnectionString => _start.IsValueCreated && _start.Value.IsCompletedSuccessfully
        ? _rabbitMq.GetConnectionString()
        : throw new InvalidOperationException($"Call {nameof(EnsureStartedAsync)} before using the containers.");

    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-alpine").Build();
    private readonly Lazy<Task> _start;

    public RabbitMqFixture()
    {
        _start = new Lazy<Task>(() => _rabbitMq.StartAsync());
    }

    /// <summary>Starts the container on the first call; later calls wait for the same start.</summary>
    public Task EnsureStartedAsync()
    {
        return _start.Value;
    }

    /// <summary>Runs <c>rabbitmqctl</c> in the container and returns its output.</summary>
    public async Task<string> ControlAsync(CancellationToken ct, params string[] arguments)
    {
        await EnsureStartedAsync();

        var result = await _rabbitMq.ExecAsync(["rabbitmqctl", "-q", .. arguments], ct);

        return result.ExitCode == 0
            ? result.Stdout
            : throw new InvalidOperationException($"rabbitmqctl {string.Join(' ', arguments)} failed: {result.Stderr}");
    }

    public ValueTask DisposeAsync()
    {
        return _rabbitMq.DisposeAsync();
    }
}

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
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
    private const string User = "test";
    private const string Password = "test";
    private const int ManagementPort = 15672;

    /// <summary>Available once <see cref="EnsureStartedAsync"/> has completed.</summary>
    public string ConnectionString => _start.IsValueCreated && _start.Value.IsCompletedSuccessfully
        ? _rabbitMq.GetConnectionString()
        : throw new InvalidOperationException($"Call {nameof(EnsureStartedAsync)} before using the containers.");

    // The management image for its HTTP API: it answers in milliseconds, where rabbitmqctl starts an Erlang VM per call
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-management-alpine")
        .WithUsername(User)
        .WithPassword(Password)
        .WithPortBinding(ManagementPort, true)
        .Build();

    private readonly HttpClient _management = new()
    {
        DefaultRequestHeaders =
        {
            Authorization = new AuthenticationHeaderValue(
                "Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes($"{User}:{Password}")))
        }
    };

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

    /// <summary>Creates a virtual host the user has every right on, so that a test has exchanges and queues of its own.</summary>
    /// <param name="name">The name of the virtual host.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The connection string to the virtual host.</returns>
    public async Task<string> CreateVirtualHostAsync(string name, CancellationToken ct)
    {
        await EnsureStartedAsync();

        await SendAsync(HttpMethod.Put, $"vhosts/{name}", new { }, ct);
        await SendAsync(HttpMethod.Put, $"permissions/{name}/{User}", new { configure = ".*", write = ".*", read = ".*" }, ct);

        return new UriBuilder(ConnectionString) { Path = name }.Uri.ToString();
    }

    /// <summary>Deletes a virtual host with its exchanges and queues.</summary>
    /// <param name="name">The name of the virtual host.</param>
    /// <param name="ct">The cancellation token.</param>
    public Task DeleteVirtualHostAsync(string name, CancellationToken ct)
    {
        return SendAsync(HttpMethod.Delete, $"vhosts/{name}", null, ct);
    }

    public async ValueTask DisposeAsync()
    {
        _management.Dispose();
        await _rabbitMq.DisposeAsync();
    }

    private async Task SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var url = $"http://{_rabbitMq.Hostname}:{_rabbitMq.GetMappedPublicPort(ManagementPort)}/api/{path}";
        using var request = new HttpRequestMessage(method, url);
        request.Content = body is null ? null : JsonContent.Create(body);

        using var response = await _management.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }
}

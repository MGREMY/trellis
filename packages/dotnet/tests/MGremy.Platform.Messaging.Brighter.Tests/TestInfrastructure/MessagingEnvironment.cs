using MGremy.Tests.Shared.Containers;
using MGremy.Tests.Shared.Database;
using Npgsql;
using RabbitMQ.Client;

namespace MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;

/// <summary>A database and a RabbitMQ virtual host for one test, and the hosts it starts on them.</summary>
public sealed class MessagingEnvironment : IAsyncDisposable
{
    private readonly TestDatabase _database;
    private readonly RabbitMqFixture? _rabbitMq;
    private readonly string _virtualHost;
    private readonly List<MessagingHost> _hosts = [];

    public string Database => _database.ConnectionString;

    public string RabbitMq { get; }

    private MessagingEnvironment(TestDatabase database, RabbitMqFixture? rabbitMq, string virtualHost)
    {
        _database = database;
        _rabbitMq = rabbitMq;
        _virtualHost = virtualHost;
        RabbitMq = rabbitMq is null ? "" : new UriBuilder(rabbitMq.ConnectionString) { Path = virtualHost }.Uri.ToString();
    }

    /// <param name="rabbitMq">Null for a test without a Worker: it needs no broker.</param>
    public static async Task<MessagingEnvironment> CreateAsync(
        ContainersFixture containers,
        RabbitMqFixture? rabbitMq,
        CancellationToken ct,
        bool createTables = true)
    {
        var database = await TestDatabase.CreateAsync(containers, ct);
        var virtualHost = $"test-{Guid.NewGuid():N}";
        if (rabbitMq is not null)
        {
            await rabbitMq.EnsureStartedAsync();
            var user = new Uri(rabbitMq.ConnectionString).UserInfo.Split(':')[0];
            await rabbitMq.ControlAsync(ct, "add_vhost", virtualHost);
            await rabbitMq.ControlAsync(ct, "set_permissions", "-p", virtualHost, user, ".*", ".*", ".*");
        }

        var environment = new MessagingEnvironment(database, rabbitMq, virtualHost);
        await environment.ExecuteAsync("CREATE TABLE items (id uuid PRIMARY KEY, name text UNIQUE NOT NULL, version int NOT NULL)", ct);
        if (createTables) await environment.CreateTablesAsync(ct);

        return environment;
    }

    public async Task CreateTablesAsync(CancellationToken ct)
    {
        await ExecuteAsync(await File.ReadAllTextAsync("messaging-postgresql.sql", ct), ct);
    }

    /// <summary>Starts a host, stopped at the end of the test.</summary>
    public async Task<MessagingHost> StartAsync(MessagingHost host, CancellationToken ct)
    {
        _hosts.Add(host);
        await host.Host.StartAsync(ct);

        return host;
    }

    public Task<MessagingHost> StartApiAsync(CancellationToken ct, HostSetup? setup = null)
    {
        return StartAsync(MessagingHost.Api(Database, setup), ct);
    }

    public Task<MessagingHost> StartWorkerAsync(CancellationToken ct, HostSetup? setup = null)
    {
        return StartAsync(MessagingHost.Worker(Database, RabbitMq, setup), ct);
    }

    /// <summary>
    ///     Starts a Worker, and returns what makes the broker lose it for good. Closing its connections is not enough: its
    ///     client opens them again, which a killed process does not.
    /// </summary>
    public async Task<Func<Task>> StartMortalWorkerAsync(CancellationToken ct, HostSetup setup)
    {
        var user = $"mortal-{Guid.NewGuid():N}";
        await ControlAsync(ct, "add_user", user, user);
        await ControlAsync(ct, "set_permissions", "-p", _virtualHost, user, ".*", ".*", ".*");
        var address = new UriBuilder(RabbitMq) { UserName = user, Password = user }.Uri.AbsoluteUri;
        await StartAsync(MessagingHost.Worker(Database, address, setup), ct);

        return async () =>
        {
            await ControlAsync(ct, "delete_user", user);
            await ControlAsync(ct, "close_all_user_connections", user, "killed");
        };
    }

    public async Task ExecuteAsync(string sql, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(Database);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(ct);
    }

    public Task<List<string>> QueryAsync(string sql, CancellationToken ct)
    {
        return _database.QueryAsync(sql, ct);
    }

    public async Task<int> CountAsync(string from, CancellationToken ct)
    {
        return int.Parse((await QueryAsync($"SELECT count(*)::text FROM {from}", ct)).Single());
    }

    /// <summary>The number of items, then of messages in the outbox.</summary>
    public async Task<(int Items, int Messages)> StateAsync(CancellationToken ct)
    {
        return (await CountAsync("items", ct), await CountAsync("messaging.outbox", ct));
    }

    public Task<string> ControlAsync(CancellationToken ct, params string[] arguments)
    {
        return _rabbitMq!.ControlAsync(ct, arguments);
    }

    /// <summary>The queues of the virtual host and their messages.</summary>
    public async Task<Dictionary<string, int>> QueuesAsync(CancellationToken ct)
    {
        var output = await ControlAsync(ct, "list_queues", "-p", _virtualHost, "--no-table-headers", "name", "messages");

        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('\t')).ToDictionary(x => x[0], x => int.Parse(x[1]));
    }

    /// <summary>The queues bound to an exchange, with their routing key.</summary>
    public async Task<string[]> BindingsAsync(string exchange, CancellationToken ct)
    {
        var output = await ControlAsync(ct, "list_bindings", "-p", _virtualHost, "--no-table-headers", "source_name", "destination_name", "routing_key");

        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('\t'))
            .Where(x => x[0] == exchange).Select(x => $"{x[1]} <- {x[2]}").Order().ToArray();
    }

    public async Task WithChannelAsync(Func<IChannel, Task> action, CancellationToken ct)
    {
        await using var connection = await new ConnectionFactory { Uri = new Uri(RabbitMq) }.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), ct);
        await action(channel);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var host in _hosts)
            await host.DisposeAsync();

        if (_rabbitMq is not null) await _rabbitMq.ControlAsync(CancellationToken.None, "delete_vhost", _virtualHost);
        await _database.DisposeAsync();
    }
}

public static class Eventually
{
    /// <summary>Waits for a condition, 30 seconds at most unless told otherwise.</summary>
    public static async Task TrueAsync(Func<Task<bool>> condition, CancellationToken ct, int seconds = 30)
    {
        for (var i = 0; i < seconds * 10; i++)
        {
            if (await condition()) return;

            await Task.Delay(100, ct);
        }

        (await condition()).ShouldBeTrue($"The condition was not met after {seconds} seconds.");
    }

    public static Task TrueAsync(Func<bool> condition, CancellationToken ct, int seconds = 30)
    {
        return TrueAsync(() => Task.FromResult(condition()), ct, seconds);
    }
}

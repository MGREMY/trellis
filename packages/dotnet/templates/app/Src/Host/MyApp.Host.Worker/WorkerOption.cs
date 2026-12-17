namespace MyApp.Host.Worker;

/// <summary>
///     Configuration schema of the Worker, bound from the <see cref="SectionKey" /> section.
///     The modules have their own section: <c>Modules:{Module}</c>.
/// </summary>
public sealed class WorkerOption
{
    public const string SectionKey = "Worker";

    public WorkerDatabaseOption Database { get; set; } = new();
    public WorkerCacheOption Cache { get; set; } = new();
    public WorkerMessageBrokerOption MessageBroker { get; set; } = new();
}

public sealed class WorkerDatabaseOption
{
    public string ConnectionString { get; set; } = string.Empty;
}

public sealed class WorkerCacheOption
{
    public string ConnectionString { get; set; } = string.Empty;
}

public sealed class WorkerMessageBrokerOption
{
    /// <summary>Address of RabbitMQ: <c>amqp://user:password@host:port</c>, or <c>amqps://</c>.</summary>
    public string ConnectionString { get; set; } = string.Empty;
}

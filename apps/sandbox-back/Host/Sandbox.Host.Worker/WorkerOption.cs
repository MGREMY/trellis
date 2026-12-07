namespace Sandbox.Host.Worker;

/// <summary>The configuration of the Worker, except its modules (<c>Modules:{Module}</c>).</summary>
public sealed class WorkerOption
{
    public const string SectionKey = "Worker";

    public static readonly IReadOnlyList<string> RequiredKeys =
        ["Database:ConnectionString", "Cache:ConnectionString", "MessageBroker:ConnectionString"];

    public WorkerConnectionOption Database { get; set; } = new();

    public WorkerConnectionOption Cache { get; set; } = new();

    public WorkerConnectionOption MessageBroker { get; set; } = new();
}

public sealed class WorkerConnectionOption
{
    public string ConnectionString { get; set; } = string.Empty;
}

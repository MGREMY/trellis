using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace MGremy.Tests.Shared.Containers;

/// <summary>
/// Starts SeaweedFS once for a whole test assembly, with its S3 API and without authentication: any access key is
/// accepted. Only the projects declaring <c>[assembly: AssemblyFixture(typeof(SeaweedFsFixture))]</c> use it.
/// </summary>
/// <remarks>
/// Testcontainers has no SeaweedFS module, hence the generic container. Like <see cref="ContainersFixture"/>, the
/// container is started lazily by <see cref="EnsureStartedAsync"/> and not by xUnit, so a unit-only run
/// (<c>--filter-trait "Category=Unit"</c>) needs no Docker.
/// </remarks>
public sealed class SeaweedFsFixture : IAsyncDisposable
{
    private const int S3Port = 8333;

    /// <summary>The address of the S3 API, available once <see cref="EnsureStartedAsync"/> has completed.</summary>
    public string ServiceUrl => _start.IsValueCreated && _start.Value.IsCompletedSuccessfully
        ? $"http://{_seaweedFs.Hostname}:{_seaweedFs.GetMappedPublicPort(S3Port)}"
        : throw new InvalidOperationException($"Call {nameof(EnsureStartedAsync)} before using the containers.");

    private readonly IContainer _seaweedFs = new ContainerBuilder("chrislusf/seaweedfs:4.57")
        // Each bucket is a collection with volumes of its own: by default the server has 8 volumes of 30 GB, used up
        // after a few buckets. Small volumes, as many as the disk holds, give one bucket per test
        .WithCommand("server", "-s3", "-master.volumeSizeLimitMB=64", "-volume.max=0")
        .WithPortBinding(S3Port, true)
        // Listing the buckets needs the master, the volume and the filer behind the S3 API: they are all up then
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request
            .ForPort(S3Port)
            .ForPath("/")))
        .Build();

    private readonly Lazy<Task> _start;

    public SeaweedFsFixture()
    {
        _start = new Lazy<Task>(() => _seaweedFs.StartAsync());
    }

    /// <summary>Starts the container on the first call; later calls wait for the same start.</summary>
    public Task EnsureStartedAsync()
    {
        return _start.Value;
    }

    public ValueTask DisposeAsync()
    {
        return _seaweedFs.DisposeAsync();
    }
}

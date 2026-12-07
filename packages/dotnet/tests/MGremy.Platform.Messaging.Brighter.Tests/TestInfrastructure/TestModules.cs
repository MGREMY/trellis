using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.TestModules.Samples;

namespace MGremy.Platform.Messaging.Brighter.Tests.TestInfrastructure;

// The samples module declares the messages: SampleMessage, an event, and PurgeSamples, its command. Alpha and beta only
// handle them.

public sealed class AlphaDefinition : IModuleDefinition
{
    public string Id => "alpha";
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

public sealed class BetaDefinition : IModuleDefinition
{
    public string Id => "beta";
    public IReadOnlyList<string> Requires => [];
    public IReadOnlyList<string> Optional => [];
    public IReadOnlyList<string> Permissions => [];
}

public sealed class AlphaHandler(Script script, IServiceProvider services) : IMessageHandler<SampleMessage>
{
    public const string Queue = "alpha.on.samples.sample-message";

    public Task HandleAsync(SampleMessage message, CancellationToken ct) => script.RunAsync("alpha", message.Id, services);
}

public sealed class BetaHandler(Script script, IServiceProvider services) : IMessageHandler<SampleMessage>
{
    public const string Queue = "beta.on.samples.sample-message";

    public Task HandleAsync(SampleMessage message, CancellationToken ct) => script.RunAsync("beta", message.Id, services);
}

public sealed class PurgeHandler(Script script, IServiceProvider services) : IMessageHandler<PurgeSamples>
{
    public const string Queue = "samples.on.samples.purge-samples";

    public Task HandleAsync(PurgeSamples message, CancellationToken ct) => script.RunAsync("purge", Guid.Empty, services);
}

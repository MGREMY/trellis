using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.TestModules.Samples;

namespace MGremy.Platform.Tests.TestInfrastructure;

public sealed record AlphaMessage(Guid Id);

public sealed record AlphaCommand;

public sealed class AlphaMessageHandler : IMessageHandler<AlphaMessage>
{
    public Task HandleAsync(AlphaMessage message, CancellationToken ct) => Task.CompletedTask;
}

public sealed class OtherAlphaMessageHandler : IMessageHandler<AlphaMessage>
{
    public Task HandleAsync(AlphaMessage message, CancellationToken ct) => Task.CompletedTask;
}

public sealed class SampleMessageHandler : IMessageHandler<SampleMessage>
{
    public Task HandleAsync(SampleMessage message, CancellationToken ct) => Task.CompletedTask;
}

public sealed class OtherSampleMessageHandler : IMessageHandler<SampleMessage>
{
    public Task HandleAsync(SampleMessage message, CancellationToken ct) => Task.CompletedTask;
}

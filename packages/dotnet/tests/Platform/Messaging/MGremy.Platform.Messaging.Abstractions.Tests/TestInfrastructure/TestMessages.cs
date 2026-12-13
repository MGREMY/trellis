namespace MGremy.Platform.Messaging.Abstractions.Tests.TestInfrastructure;

public sealed record AlphaMessage(Guid Id, string Title);

public sealed record AlphaCommand;

public sealed record BetaMessage(Guid Id);

/// <summary>Keeps what it handled, so a test sees the message the body was read into.</summary>
public sealed class AlphaMessageHandler : IMessageHandler<AlphaMessage>
{
    public List<AlphaMessage> Handled { get; } = [];

    public Task HandleAsync(AlphaMessage message, CancellationToken ct)
    {
        Handled.Add(message);

        return Task.CompletedTask;
    }
}

public sealed class OtherAlphaMessageHandler : IMessageHandler<AlphaMessage>
{
    public Task HandleAsync(AlphaMessage message, CancellationToken ct) => Task.CompletedTask;
}

public sealed class BetaMessageHandler : IMessageHandler<BetaMessage>
{
    public Task HandleAsync(BetaMessage message, CancellationToken ct) => Task.CompletedTask;
}

using System.Globalization;
using System.Text.Json;
using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MGremy.Platform.Messaging.Abstractions.Consumers;

/// <summary>
///     Records what a module consumes, without knowing the library that will deliver the messages.
/// </summary>
internal sealed class ConsumersBuilder : IConsumersBuilder
{
    private readonly IModuleBuilder _module;

    public IServiceCollection Services => _module.Services;

    public ConsumersBuilder(IModuleBuilder module)
    {
        _module = module;
    }

    public IConsumersBuilder Handle<TMessage, THandler>(string publisherId)
        where TMessage : class
        where THandler : class, IMessageHandler<TMessage>
    {
        var messageName = MessageNames.Message(publisherId, typeof(TMessage));
        var queueName = $"{_module.ModuleId}.on.{messageName}";

        // The modules register one after the other in the same collection: the one coming second sees the first one
        if (Registered<MessageHandlerRegistration>().FirstOrDefault(x => x.QueueName == queueName) is { } existing)
        {
            _module.ReportProblem(
                $"The queue '{queueName}' has several handlers: {existing.HandlerName}, {typeof(THandler).Name}. " +
                "A module handles a message once.");

            return this;
        }

        // Under its own type: several modules can handle the same message, each one from its own queue
        Services.TryAddScoped<THandler>();
        Services.AddSingleton(new MessageHandlerRegistration(
            _module.ModuleId,
            publisherId,
            typeof(THandler).Name,
            messageName,
            queueName,
            ReadParallelism(typeof(TMessage)),
            HandleAsync<TMessage, THandler>));

        return this;
    }

    private static Task HandleAsync<TMessage, THandler>(IServiceProvider services, string body, CancellationToken ct)
        where TMessage : class
        where THandler : class, IMessageHandler<TMessage>
    {
        // A body of "null" reads as null: the handler would get a message it cannot use
        var message = JsonSerializer.Deserialize<TMessage>(body, JsonSerializerOptions.Web)
                      ?? throw new JsonException($"The body of the message is null, not a {typeof(TMessage).Name}.");

        return services.GetRequiredService<THandler>().HandleAsync(message, ct);
    }

    private IEnumerable<T> Registered<T>()
    {
        return Services
            .Where(x => x.ServiceType == typeof(T))
            .Select(x => x.ImplementationInstance)
            .OfType<T>();
    }

    private int ReadParallelism(Type messageType)
    {
        var setting = _module.Configuration.GetSection(
            $"{MessagingAbstractionsConstants.ConsumersSection}:{messageType.Name}:{MessagingAbstractionsConstants.ParallelismKey}");
        if (string.IsNullOrWhiteSpace(setting.Value)) return MessagingAbstractionsConstants.DefaultParallelism;

        if (int.TryParse(setting.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var parallelism) &&
            parallelism > 0)
            return parallelism;

        _module.ReportProblem($"'{setting.Path}' is '{setting.Value}': it must be a whole number, 1 or more.");

        return MessagingAbstractionsConstants.DefaultParallelism;
    }
}

using System.Globalization;
using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MGremy.Platform.Messaging;

/// <summary>
///     Records what a module consumes, without knowing the library that will deliver the messages.
/// </summary>
internal sealed class ConsumersBuilder : IConsumersBuilder
{
    private readonly string _moduleId;
    private readonly IConfigurationSection _section;
    private readonly ModuleCatalog _catalog;
    private readonly List<string> _problems = [];

    public IServiceCollection Services { get; }

    /// <summary>Gets the wrong settings met so far, reported with the other problems of the startup.</summary>
    public IReadOnlyList<string> Problems => _problems;

    public ConsumersBuilder(
        IServiceCollection services,
        string moduleId,
        IConfigurationSection section,
        ModuleCatalog catalog)
    {
        Services = services;
        _moduleId = moduleId;
        _section = section;
        _catalog = catalog;
    }

    public IConsumersBuilder Handle<TMessage, THandler>()
        where TMessage : class
        where THandler : class, IMessageHandler<TMessage>
    {
        var publisherId = _catalog.GetModuleId(typeof(TMessage));

        // Under its own type: several modules can handle the same message, each one from its own queue
        Services.TryAddScoped<THandler>();
        Services.AddSingleton(new MessageHandlerRegistration(
            _moduleId,
            publisherId,
            typeof(TMessage),
            typeof(THandler),
            ModuleNames.Message(publisherId, typeof(TMessage)),
            ModuleNames.Queue(_moduleId, publisherId, typeof(TMessage)),
            ReadParallelism(typeof(TMessage))));

        return this;
    }

    public IConsumersBuilder Schedule<TCommand>(string cron)
        where TCommand : class, new()
    {
        var configured = _section[$"Schedules:{typeof(TCommand).Name}"];

        Services.AddSingleton(new ScheduleRegistration(
            _moduleId,
            typeof(TCommand),
            ModuleNames.Job(_moduleId, typeof(TCommand)),
            string.IsNullOrWhiteSpace(configured) ? cron : configured));

        return this;
    }
    private int ReadParallelism(Type messageType)
    {
        var setting = _section.GetSection($"Consumers:{messageType.Name}:Parallelism");
        if (string.IsNullOrWhiteSpace(setting.Value)) return 1;

        if (int.TryParse(setting.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var parallelism) && parallelism > 0)
            return parallelism;

        _problems.Add($"'{setting.Path}' is '{setting.Value}': it must be a whole number, 1 or more.");

        return 1;
    }
}

using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Modules;

internal sealed record ModuleDeclaration(
    IModuleDefinition Definition,
    ModuleKind Kind,
    Action<IServiceCollection, IConfigurationSection> Services,
    Action<IConsumersBuilder>? Consumers);

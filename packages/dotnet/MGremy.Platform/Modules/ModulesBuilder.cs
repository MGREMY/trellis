using MGremy.Platform.Abstractions.Messaging;
using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Modules;

/// <summary>
///     Declares the modules a host knows. Declaring a module does not activate it, and the order does not matter: the
///     delegates of the active modules run once every module is declared and checked.
/// </summary>
public sealed class ModulesBuilder
{
    private readonly List<ModuleDeclaration> _declarations = [];

    internal IReadOnlyList<ModuleDeclaration> Declarations => _declarations;

    internal ModulesBuilder()
    {
    }

    /// <summary>
    ///     Declares a module that is always active. The other modules can rely on it without listing it in
    ///     <see cref="IModuleDefinition.Requires" /> or <see cref="IModuleDefinition.Optional" />, where it is refused.
    /// </summary>
    /// <typeparam name="TDefinition">The definition of the module.</typeparam>
    /// <param name="services">Registers the services of the module, given its configuration section.</param>
    /// <param name="consumers">Declares the messages handled and the commands scheduled by the module.</param>
    /// <returns>This builder.</returns>
    public ModulesBuilder Core<TDefinition>(
        Action<IServiceCollection, IConfigurationSection> services,
        Action<IConsumersBuilder>? consumers = null)
        where TDefinition : class, IModuleDefinition, new()
    {
        return Add<TDefinition>(ModuleKind.Core, services, consumers);
    }

    /// <summary>
    ///     Declares a module running in this process when <c>Enabled</c> is <c>true</c> in its configuration section.
    /// </summary>
    /// <typeparam name="TDefinition">The definition of the module.</typeparam>
    /// <param name="services">Registers the services of the module, given its configuration section.</param>
    /// <param name="consumers">Declares the messages handled and the commands scheduled by the module.</param>
    /// <returns>This builder.</returns>
    public ModulesBuilder Module<TDefinition>(
        Action<IServiceCollection, IConfigurationSection> services,
        Action<IConsumersBuilder>? consumers = null)
        where TDefinition : class, IModuleDefinition, new()
    {
        return Add<TDefinition>(ModuleKind.Local, services, consumers);
    }

    /// <summary>
    ///     Declares a module running in another process, reached through a client when <c>Enabled</c> is <c>true</c> in
    ///     its configuration section.
    /// </summary>
    /// <typeparam name="TDefinition">The definition of the module.</typeparam>
    /// <param name="client">Registers the client implementing the services of the module.</param>
    /// <returns>This builder.</returns>
    public ModulesBuilder Remote<TDefinition>(Action<IServiceCollection> client)
        where TDefinition : class, IModuleDefinition, new()
    {
        return Remote<TDefinition>((services, _) => client(services));
    }

    /// <inheritdoc cref="Remote{TDefinition}(Action{IServiceCollection})" />
    /// <param name="client">
    ///     Registers the client implementing the services of the module, given its configuration section.
    /// </param>
    public ModulesBuilder Remote<TDefinition>(Action<IServiceCollection, IConfigurationSection> client)
        where TDefinition : class, IModuleDefinition, new()
    {
        return Add<TDefinition>(ModuleKind.Remote, client, consumers: null);
    }

    private ModulesBuilder Add<TDefinition>(
        ModuleKind kind,
        Action<IServiceCollection, IConfigurationSection> services,
        Action<IConsumersBuilder>? consumers)
        where TDefinition : class, IModuleDefinition, new()
    {
        _declarations.Add(new ModuleDeclaration(new TDefinition(), kind, services, consumers));

        return this;
    }
}

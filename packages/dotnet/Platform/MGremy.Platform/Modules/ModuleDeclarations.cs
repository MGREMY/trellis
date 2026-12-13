using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Modules;

internal enum ModuleKind
{
    Core,
    Local,
    Remote,
}

internal sealed record ModuleDeclaration(
    IModuleDefinition Definition,
    ModuleKind Kind,
    Action<IModuleBuilder> Register)
{
    /// <summary>Gets the configuration section of a module: <c>blog-posts</c> gives <c>Modules:BlogPosts</c>.</summary>
    /// <param name="moduleId">The identifier of the module, this one or another one it requires.</param>
    /// <returns>The path of the section.</returns>
    public static string ConfigurationSection(string moduleId)
    {
        // By hand: JsonNamingPolicy.PascalCase keeps the dashes, blog-posts would give Blog-Posts
        var words = moduleId.Split('-', StringSplitOptions.RemoveEmptyEntries);

        return $"Modules:{string.Concat(words.Select(x => char.ToUpperInvariant(x[0]) + x[1..]))}";
    }
}

/// <summary>
///     Declares the modules a host knows. Declaring a module does not activate it, and the order does not matter: the
///     delegates of the active modules run once every module is declared and checked.
/// </summary>
public sealed class ModuleDeclarations
{
    private readonly List<ModuleDeclaration> _declarations = [];

    internal IReadOnlyList<ModuleDeclaration> All => _declarations;

    internal ModuleDeclarations()
    {
    }

    /// <summary>
    ///     Declares a module that is always active. The other modules can rely on it without listing it in
    ///     <see cref="IModuleDefinition.Requires" /> or <see cref="IModuleDefinition.Optional" />, where it is refused.
    /// </summary>
    /// <typeparam name="TDefinition">The definition of the module.</typeparam>
    /// <param name="register">Registers the module: its services, and what the platform packages add to it.</param>
    /// <returns>This builder.</returns>
    public ModuleDeclarations Core<TDefinition>(Action<IModuleBuilder> register)
        where TDefinition : class, IModuleDefinition, new()
    {
        return Add<TDefinition>(ModuleKind.Core, register);
    }

    /// <summary>
    ///     Declares a module running in this process when <c>Enabled</c> is <c>true</c> in its configuration section.
    /// </summary>
    /// <typeparam name="TDefinition">The definition of the module.</typeparam>
    /// <param name="register">Registers the module: its services, and what the platform packages add to it.</param>
    /// <returns>This builder.</returns>
    public ModuleDeclarations Module<TDefinition>(Action<IModuleBuilder> register)
        where TDefinition : class, IModuleDefinition, new()
    {
        return Add<TDefinition>(ModuleKind.Local, register);
    }

    /// <summary>
    ///     Declares a module running in another process, reached through a client when <c>Enabled</c> is <c>true</c> in
    ///     its configuration section.
    /// </summary>
    /// <typeparam name="TDefinition">The definition of the module.</typeparam>
    /// <param name="client">Registers the client implementing the services of the module.</param>
    /// <returns>This builder.</returns>
    public ModuleDeclarations Remote<TDefinition>(Action<IServiceCollection> client)
        where TDefinition : class, IModuleDefinition, new()
    {
        return Remote<TDefinition>((services, _) => client(services));
    }

    /// <inheritdoc cref="Remote{TDefinition}(Action{IServiceCollection})" />
    /// <param name="client">
    ///     Registers the client implementing the services of the module, given its configuration section.
    /// </param>
    public ModuleDeclarations Remote<TDefinition>(Action<IServiceCollection, IConfigurationSection> client)
        where TDefinition : class, IModuleDefinition, new()
    {
        // The client only: the module itself, its handlers included, runs in the other process
        return Add<TDefinition>(ModuleKind.Remote, module => client(module.Services, module.Configuration));
    }

    private ModuleDeclarations Add<TDefinition>(ModuleKind kind, Action<IModuleBuilder> register)
        where TDefinition : class, IModuleDefinition, new()
    {
        _declarations.Add(new ModuleDeclaration(new TDefinition(), kind, register));

        return this;
    }
}

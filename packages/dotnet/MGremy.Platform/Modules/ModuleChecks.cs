using System.Text.RegularExpressions;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.Modules;

/// <summary>
///     The checks of the modules. Each one returns every problem it finds, so that they are all reported at once.
/// </summary>
internal static partial class ModuleChecks
{
    // Routes of the platform and of the host, next to the /{id} of the modules
    private static readonly string[] ReservedIds = ["modules", "health"];

    /// <summary>Checks the definitions alone: they are wrong whatever the configuration.</summary>
    public static IEnumerable<string> CheckDefinitions(IReadOnlyList<ModuleDeclaration> declarations)
    {
        var kinds = declarations.ToLookup(x => x.Definition.Id, x => x.Kind);

        // By section rather than by id: blog-posts and blogposts would share their configuration
        foreach (var group in declarations
                     .Where(x => IdRegex().IsMatch(x.Definition.Id))
                     .GroupBy(x => ModuleNames.ConfigurationSection(x.Definition.Id), StringComparer.OrdinalIgnoreCase)
                     .Where(x => x.Count() > 1))
            yield return $"Several modules use the configuration section '{group.Key}': " +
                         $"{string.Join(", ", group.Select(x => $"'{x.Definition.Id}' ({x.Definition.GetType().Name})"))}. " +
                         "The id of a module must be unique.";

        foreach (var definition in declarations.Select(x => x.Definition))
        {
            var id = definition.Id;

            if (!IdRegex().IsMatch(id))
                yield return $"The id '{id}' ({definition.GetType().Name}) is not valid: it must match {IdRegex()}.";

            if (ReservedIds.Contains(id))
                yield return $"The id '{id}' ({definition.GetType().Name}) is reserved by the platform.";

            foreach (var (property, dependency) in definition.Requires.Select(x => (nameof(definition.Requires), x))
                         .Concat(definition.Optional.Select(x => (nameof(definition.Optional), x))))
                if (!kinds.Contains(dependency))
                    yield return $"The module '{id}' lists '{dependency}' in {property}, which is not a declared module.";
                else if (kinds[dependency].Contains(ModuleKind.Core))
                    yield return $"The module '{id}' lists '{dependency}' in {property}: a core module is always active and must not be listed.";

            foreach (var permission in definition.Permissions)
                if (!permission.StartsWith($"{id}:", StringComparison.Ordinal) || permission.Length == id.Length + 1)
                    yield return $"The permission '{permission}' of the module '{id}' must look like '{id}:<action>'.";
        }
    }

    /// <summary>Checks that the configuration activates the modules required by the active ones.</summary>
    public static IEnumerable<string> CheckRequires(
        IReadOnlyList<ModuleDeclaration> declarations,
        IReadOnlyDictionary<string, ModuleStatus> statuses)
    {
        return
            from declaration in declarations
            let id = declaration.Definition.Id
            where statuses[id] is not ModuleStatus.Disabled
            from required in declaration.Definition.Requires
            // An unknown id is already reported by CheckDefinitions
            where statuses.TryGetValue(required, out var status) && status is ModuleStatus.Disabled
            select $"The module '{id}' requires '{required}', which is not active: " +
                   $"set '{ModuleNames.ConfigurationSection(required)}:Enabled' to true or disable '{id}'.";
    }

    /// <summary>Reads the status of every module from the configuration.</summary>
    public static IEnumerable<string> ReadStatuses(
        IReadOnlyList<ModuleDeclaration> declarations,
        IConfiguration configuration,
        Dictionary<string, ModuleStatus> statuses)
    {
        foreach (var (definition, kind, _, _) in declarations)
        {
            var key = $"{ModuleNames.ConfigurationSection(definition.Id)}:Enabled";
            var enabled = kind is ModuleKind.Core;

            if (!enabled && configuration[key] is { Length: > 0 } value && !bool.TryParse(value, out enabled))
                yield return $"'{key}' is '{value}': it must be true or false.";

            statuses[definition.Id] = (enabled, kind) switch
            {
                (false, _) => ModuleStatus.Disabled,
                (true, ModuleKind.Remote) => ModuleStatus.Remote,
                (true, _) => ModuleStatus.Local,
            };
        }
    }

    /// <summary>Checks what the active modules registered: nothing can be claimed twice.</summary>
    public static IEnumerable<string> CheckRegistrations(IServiceCollection services)
    {
        foreach (var group in Instances<ModuleOwnership>().Distinct().GroupBy(x => x.EntityType).Where(x => x.Count() > 1))
            yield return $"The entity '{group.Key}' has several owners: {string.Join(", ", group.Select(x => $"'{x.ModuleId}'"))}.";

        foreach (var group in Instances<MessageHandlerRegistration>().GroupBy(x => x.QueueName).Where(x => x.Count() > 1))
            yield return $"The queue '{group.Key}' has several handlers: {string.Join(", ", group.Select(x => x.HandlerType.Name))}. " +
                         "A module handles a message once.";

        foreach (var group in Instances<ScheduleRegistration>().GroupBy(x => x.JobName).Where(x => x.Count() > 1))
            yield return $"The job '{group.Key}' is scheduled several times.";

        IEnumerable<T> Instances<T>()
        {
            return services
                .Where(x => x.ServiceType == typeof(T))
                .Select(x => x.ImplementationInstance)
                .OfType<T>();
        }
    }

    // \z and not $, which accepts a trailing line break
    [GeneratedRegex(@"^[a-z][a-z0-9-]*\z")]
    private static partial Regex IdRegex();
}

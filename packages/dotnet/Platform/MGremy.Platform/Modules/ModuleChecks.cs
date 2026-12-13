using System.Text.RegularExpressions;
using MGremy.Platform.Abstractions.Modules;
using Microsoft.Extensions.Configuration;

namespace MGremy.Platform.Modules;

/// <summary>
///     The checks of the modules: their definitions, their status in the configuration and their requirements. Every
///     problem is reported at once.
/// </summary>
internal static partial class ModuleChecks
{
    // \z and not $, which accepts a trailing line break
    [GeneratedRegex(@"^[a-z][a-z0-9-]*\z")]
    private static partial Regex IdRegex();

    // Routes of the platform and of the host, next to the /{id} of the modules
    private static readonly string[] ReservedIds = ["modules", "health"];

    /// <summary>
    ///     Checks the modules and reads their status from the configuration.
    /// </summary>
    /// <param name="declarations">The declared modules.</param>
    /// <param name="configuration">The configuration of the host.</param>
    /// <returns>The status of every module, by id.</returns>
    /// <exception cref="PlatformStartupException">The modules are not consistent. The exception lists every problem.</exception>
    public static IReadOnlyDictionary<string, ModuleStatus> ReadStatuses(
        IReadOnlyList<ModuleDeclaration> declarations,
        IConfiguration configuration)
    {
        var problems = new List<string>(CheckDefinitions(declarations));
        var statuses = new Dictionary<string, ModuleStatus>();

        foreach (var (definition, kind, _) in declarations)
        {
            var key = $"{ModuleDeclaration.ConfigurationSection(definition.Id)}:Enabled";
            var enabled = kind is ModuleKind.Core;

            if (!enabled && configuration[key] is { Length: > 0 } value && !bool.TryParse(value, out enabled))
                problems.Add($"'{key}' is '{value}': it must be true or false.");

            statuses[definition.Id] = (enabled, kind) switch
            {
                (false, _) => ModuleStatus.Disabled,
                (true, ModuleKind.Remote) => ModuleStatus.Remote,
                (true, _) => ModuleStatus.Local,
            };
        }

        problems.AddRange(CheckRequires(declarations, statuses));
        PlatformStartupException.ThrowIfNotEmpty(problems);

        return statuses;
    }

    // The definitions alone: they are wrong whatever the configuration
    private static IEnumerable<string> CheckDefinitions(IReadOnlyList<ModuleDeclaration> declarations)
    {
        var kinds = declarations.ToLookup(x => x.Definition.Id, x => x.Kind);

        // By section rather than by id: blog-posts and blogposts would share their configuration
        foreach (var group in declarations
                     .Where(x => IdRegex().IsMatch(x.Definition.Id))
                     .GroupBy(x => ModuleDeclaration.ConfigurationSection(x.Definition.Id), StringComparer.OrdinalIgnoreCase)
                     .Where(x => x.Count() > 1))
        {
            yield return $"Several modules use the configuration section '{group.Key}': " +
                         $"{string.Join(", ", group.Select(x => $"'{x.Definition.Id}' ({x.Definition.GetType().Name})"))}. " +
                         "The id of a module must be unique.";
        }

        foreach (var definition in declarations.Select(x => x.Definition))
        {
            if (!IdRegex().IsMatch(definition.Id))
                yield return
                    $"The id '{definition.Id}' ({definition.GetType().Name}) is not valid: it must match {IdRegex()}.";

            if (ReservedIds.Contains(definition.Id))
                yield return $"The id '{definition.Id}' ({definition.GetType().Name}) is reserved by the platform.";

            foreach (var requirements in definition.Requires
                         .Select(x => (nameof(definition.Requires), x))
                         .Concat(definition.Optional.Select(x => (nameof(definition.Optional), x))))
            {
                var (property, dependency) = requirements;

                if (!kinds.Contains(dependency))
                    yield return
                        $"The module '{definition.Id}' lists '{dependency}' in {property}, which is not a declared module.";
                else if (kinds[dependency].Contains(ModuleKind.Core))
                    yield return
                        $"The module '{definition.Id}' lists '{dependency}' in {property}: a core module is always active and must not be listed.";
            }

            foreach (var permission in definition.Permissions
                         .Where(x => !x.StartsWith($"{definition.Id}:", StringComparison.Ordinal)
                                     || x.Length == definition.Id.Length + 1))
            {
                yield return
                    $"The permission '{permission}' of the module '{definition.Id}' must look like '{definition.Id}:<action>'.";
            }
        }
    }

    // The configuration must activate the modules required by the active ones
    private static IEnumerable<string> CheckRequires(
        IReadOnlyList<ModuleDeclaration> declarations,
        IReadOnlyDictionary<string, ModuleStatus> statuses)
    {
        return declarations
            .Where(x => statuses[x.Definition.Id] is not ModuleStatus.Disabled)
            .SelectMany(x => x.Definition.Requires.Select(required => (x.Definition.Id, required)))
            // An unknown id is already reported by CheckDefinitions
            .Where(x => statuses.TryGetValue(x.required, out var status) && status is ModuleStatus.Disabled)
            .Select(x => $"The module '{x.Id}' requires '{x.required}', which is not active: " +
                         $"set '{ModuleDeclaration.ConfigurationSection(x.required)}:Enabled' to true or disable '{x.Id}'.");
    }
}

using System.Reflection;
using MGremy.Platform.Modules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace MGremy.Platform.Data;

/// <summary>
///     Puts the tables of each module in their own SQL schema.
/// </summary>
public static class ModuleSchemaExtensions
{
    extension(ModelBuilder modelBuilder)
    {
        /// <summary>
        ///     Gives each entity the schema of its module, named after the first namespace segment below the namespace of
        ///     the <see cref="DbContext" />: <c>Domain.Models.UserGroups.Group</c> goes to <c>user_groups</c> when the
        ///     context is in <c>Domain.Models</c>. An entity next to the context stays in the default schema, and a schema
        ///     set explicitly is kept.
        /// </summary>
        /// <remarks>
        ///     Call it at the end of <c>OnModelCreating</c>, once the entities are configured. The entities of an assembly
        ///     without <see cref="DbContext" /> (those of a library) are left as they are.
        /// </remarks>
        /// <returns>The model builder.</returns>
        /// <exception cref="InvalidOperationException">
        ///     An entity is in the assembly of a context, but not below its namespace.
        /// </exception>
        public ModelBuilder UseModuleSchemas()
        {
            var rootNamespaces = new Dictionary<Assembly, string[]>();

            foreach (var entity in modelBuilder.Model.GetEntityTypes().ToArray())
            {
                if (!HasOwnTable(entity) || HasExplicitSchema(entity))
                    continue;

                // An owned type can be shared between modules: its table belongs to the module of its owner
                var type = GetOwner(entity).ClrType;

                if (!rootNamespaces.TryGetValue(type.Assembly, out var roots))
                    rootNamespaces[type.Assembly] = roots = GetContextNamespaces(type.Assembly);

                if (roots is not [] && GetModuleSegment(type, roots) is { } segment)
                    entity.SetSchema(ModuleNames.Schema(ModuleNames.ToKebabCase(segment)));
            }

            return modelBuilder;
        }
    }

    // ToTable("name") alone also records a schema, an empty one: only a schema with a value was chosen by the model
    private static bool HasExplicitSchema(IMutableEntityType entity)
    {
        return entity[RelationalAnnotationNames.Schema] is string;
    }

    // Views, JSON columns, types sharing the table of their owner or of their base type: nothing to place
    private static bool HasOwnTable(IMutableEntityType entity)
    {
        if (entity.GetTableName() is not { } table || entity.IsMappedToJson()) return false;
        if (entity.BaseType is { } baseType && baseType.GetTableName() == table) return false;

        return entity.FindOwnership() is not { } ownership || ownership.PrincipalEntityType.GetTableName() != table;
    }

    private static IMutableEntityType GetOwner(IMutableEntityType entity)
    {
        while (entity.FindOwnership() is { } ownership) entity = ownership.PrincipalEntityType;

        return entity;
    }

    private static string[] GetContextNamespaces(Assembly assembly)
    {
        // The longest first: the closest context wins when an assembly holds several
        return assembly.GetTypes()
            .Where(x => x.IsSubclassOf(typeof(DbContext)))
            .Select(x => x.Namespace ?? string.Empty)
            .Distinct()
            .OrderByDescending(x => x.Length)
            .ToArray();
    }

    private static string? GetModuleSegment(Type type, string[] roots)
    {
        var @namespace = type.Namespace ?? string.Empty;

        foreach (var root in roots)
        {
            if (@namespace == root) return null;
            if (@namespace.StartsWith($"{root}.", StringComparison.Ordinal)) return @namespace[(root.Length + 1)..].Split('.')[0];
        }

        throw new InvalidOperationException(
            $"The schema of '{type}' cannot be found: it is not below the namespace of a DbContext of its assembly ({string.Join(", ", roots)}).");
    }
}

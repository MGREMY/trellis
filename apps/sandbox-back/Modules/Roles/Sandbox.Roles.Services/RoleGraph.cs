using Sandbox.Domain.Roles;

namespace Sandbox.Roles.Services;

internal static class RoleGraph
{
    /// <summary>The roles and those they include, at any depth.</summary>
    public static HashSet<Guid> Expand(IEnumerable<Guid> roleIds, IEnumerable<RoleInclusion> inclusions)
    {
        var included = inclusions.ToLookup(x => x.RoleId, x => x.IncludedRoleId);
        var expanded = new HashSet<Guid>();
        var waiting = new Stack<Guid>(roleIds);
        while (waiting.TryPop(out var id))
            if (expanded.Add(id))
                foreach (var child in included[id])
                    waiting.Push(child);

        return expanded;
    }
}

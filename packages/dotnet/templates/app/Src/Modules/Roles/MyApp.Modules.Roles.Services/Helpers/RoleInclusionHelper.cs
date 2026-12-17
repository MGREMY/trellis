using MyApp.Domain.Models.Models;

namespace MyApp.Modules.Roles.Services.Helpers;

internal static class RoleInclusionHelper
{
    /// <summary>The roles and the ones they include, at any depth.</summary>
    public static HashSet<Guid> Expand(IEnumerable<Guid> roleIds, IEnumerable<RoleInclusion> inclusions)
    {
        var includedRoleIds = inclusions.ToLookup(x => x.RoleId, x => x.IncludedRoleId);
        var expanded = new HashSet<Guid>();
        var waiting = new Stack<Guid>(roleIds);

        while (waiting.TryPop(out var id))
        {
            if (!expanded.Add(id)) continue;

            foreach (var includedRoleId in includedRoleIds[id])
                waiting.Push(includedRoleId);
        }

        return expanded;
    }
}

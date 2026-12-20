using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// One kitchen's layout: its bins, machines, counter, trash can and rack, as a prefab (Assets/Prefabs/Layouts/). It is
/// linked from <see cref="KitchenTuning.layout"/>, so a shift picks its layout through its kitchen tuning, and the
/// <see cref="Kitchen"/> places it under itself, at its origin, when the run starts. Swapping layouts is changing that
/// one link. Implements story-020 (design/game-brief.md; plan in design/expansion/expansion-directions.md).
/// </summary>
public class KitchenLayout : MonoBehaviour
{
    private static readonly StationKind[] Required = { StationKind.Counter, StationKind.Trash, StationKind.Rack };

    /// <summary>The required stations this layout lacks, in words ("counter, trash"), or null when it has them all.</summary>
    public string Missing()
    {
        KitchenStation[] stations = GetComponentsInChildren<KitchenStation>();
        string[] missing = Required.Where(k => !stations.Any(s => s.Kind == k)).Select(k => k.ToString().ToLowerInvariant()).ToArray();
        return missing.Length == 0 ? null : string.Join(", ", missing);
    }

    /// <summary>Every ingredient the cook can get in this layout: what its bins hold and what its machines make.</summary>
    public IEnumerable<IngredientDefinition> Supplies =>
        GetComponentsInChildren<KitchenStation>().Where(s => s.Kind == StationKind.Bin && s.Ingredient != null).Select(s => s.Ingredient)
            .Concat(GetComponentsInChildren<KitchenMachine>().SelectMany(m => m.Makes)).Distinct();
}

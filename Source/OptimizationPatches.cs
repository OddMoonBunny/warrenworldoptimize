using System.Collections.Generic;
using Verse;

namespace WarrenWorldOptimize;

public static class OptimizationPatches
{
    public static bool AnyThingWithDefPrefix(ThingDef def, ref bool __result,
        Dictionary<ThingDef, List<Thing>> ___listsByDef)
    {
        if (!OptimizeMod.Settings.singleDefLookup) return true;
        __result = CoreAlgorithms.AnyInList(___listsByDef, def);
        return false;
    }

    public static bool DeregisterInCellPrefix(Thing t, IntVec3 c, Map ___map,
        List<Thing>[] ___thingGrid)
    {
        if (!OptimizeMod.Settings.singleGridRemoval) return true;
        if (!c.InBounds(___map))
        {
            Log.Error(t?.ToString() + " tried to de-register out of bounds at " + c.ToString());
            return false;
        }
        CoreAlgorithms.RemoveIfPresent(___thingGrid[___map.cellIndices.CellToIndex(c)], t);
        return false;
    }
}

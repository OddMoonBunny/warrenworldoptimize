using Verse;

namespace WarrenWorldOptimize;

public sealed class OptimizeSettings : ModSettings
{
    public bool singleDefLookup = true;
    public bool singleGridRemoval = true;
    public bool benchmark = false;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref singleDefLookup, "singleDefLookup", true);
        Scribe_Values.Look(ref singleGridRemoval, "singleGridRemoval", true);
        Scribe_Values.Look(ref benchmark, "benchmark", false);
    }
}

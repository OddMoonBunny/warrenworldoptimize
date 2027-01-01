using Verse;

namespace WarrenWorldOptimize;

public sealed class OptimizeSettings : ModSettings
{
    public bool singleDefLookup = false;
    public bool singleGridRemoval = true;
    public bool benchmark = false;
    public bool profileSystems = false;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref singleDefLookup, "singleDefLookup", false);
        Scribe_Values.Look(ref singleGridRemoval, "singleGridRemoval", true);
        Scribe_Values.Look(ref benchmark, "benchmark", false);
        Scribe_Values.Look(ref profileSystems, "profileSystems", false);
    }
}

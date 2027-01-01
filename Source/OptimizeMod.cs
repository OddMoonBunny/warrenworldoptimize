using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace WarrenWorldOptimize;

public sealed class OptimizeMod : Mod
{
    internal const string HarmonyId = "oddbunny.warrenworldoptimize";
    internal static OptimizeSettings Settings;
    private readonly bool lookupInstalled;
    private readonly bool gridInstalled;
    private readonly Harmony harmony;

    public OptimizeMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<OptimizeSettings>();
        harmony = new Harmony(HarmonyId);
        if (ModsConfig.IsActive("kentington.saveourship2"))
        {
            lookupInstalled = false;
            Log.Message("[Warren World Optimize] Lister lookup patch skipped because Save Our Ship 2 changes that method's behavior.");
        }
        else
            lookupInstalled = InstallIfUnpatched(typeof(ListerThings).GetMethod(nameof(ListerThings.AnyThingWithDef)), nameof(OptimizationPatches.AnyThingWithDefPrefix));
        gridInstalled = InstallIfUnpatched(AccessTools.Method(typeof(ThingGrid), "DeregisterInCell"), nameof(OptimizationPatches.DeregisterInCellPrefix));
        MethodInfo tick = AccessTools.Method(typeof(TickManager), nameof(TickManager.DoSingleTick));
        if (tick != null)
            harmony.Patch(tick, prefix: new HarmonyMethod(typeof(BenchmarkPatch), nameof(BenchmarkPatch.Prefix)),
                postfix: new HarmonyMethod(typeof(BenchmarkPatch), nameof(BenchmarkPatch.Postfix)));
    }

    private bool InstallIfUnpatched(MethodInfo target, string prefixName)
    {
        if (target == null)
        {
            Log.Warning($"[Warren World Optimize] Target for {prefixName} was not found; patch disabled.");
            return false;
        }
        var existing = Harmony.GetPatchInfo(target);
        if (existing != null && existing.Owners.Count > 0)
        {
            Log.Warning($"[Warren World Optimize] {target.DeclaringType?.Name}.{target.Name} has another Harmony patch; {prefixName} disabled for compatibility.");
            return false;
        }
        harmony.Patch(target, prefix: new HarmonyMethod(typeof(OptimizationPatches), prefixName));
        return true;
    }

    public override string SettingsCategory() => "Warren World Optimize";

    public override void DoSettingsWindowContents(Rect rect)
    {
        var listing = new Listing_Standard();
        listing.Begin(rect);
        listing.Label("Experimental optimizations. Changes take effect immediately. Compare TPS on the same save and speed.");
        listing.CheckboxLabeled("Single lookup for lister def checks", ref Settings.singleDefLookup);
        if (!lookupInstalled) listing.Label("Lister lookup patch skipped: Save Our Ship 2, another patch, or missing target.");
        listing.CheckboxLabeled("Single scan for thing-grid removal", ref Settings.singleGridRemoval);
        if (!gridInstalled) listing.Label("Grid removal patch skipped: target missing or patched by another mod.");
        listing.CheckboxLabeled("Measure sustained TPS (600-tick windows)", ref Settings.benchmark);
        listing.Label(BenchmarkPatch.Summary);
        listing.End();
    }
}

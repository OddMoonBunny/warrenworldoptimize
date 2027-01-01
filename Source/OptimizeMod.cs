using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace WarrenWorldOptimize;

public sealed class OptimizeMod : Mod
{
    internal const string HarmonyId = "oddbunny.warrenworldoptimize";
    internal static OptimizeSettings Settings;
    internal static readonly Dictionary<string, string> PatchStatus = new Dictionary<string, string>();
    private readonly Harmony harmony;
    private readonly List<MethodInfo> profilingTargets = new List<MethodInfo>();
    private MethodInfo gridTarget;
    private bool gridInstalled;

    public OptimizeMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<OptimizeSettings>();
        harmony = new Harmony(HarmonyId);
        // Other mods can register Harmony patches in their constructors. Inspect after startup.
        LongEventHandler.ExecuteWhenFinished(InstallPatches);
    }

    private void InstallPatches()
    {
        InstallBenchmark();
        InstallOptimization("Lister lookup", typeof(ListerThings),
            nameof(ListerThings.AnyThingWithDef), nameof(OptimizationPatches.AnyThingWithDefPrefix),
            ModsConfig.IsActive("kentington.saveourship2") ? "disabled for Save Our Ship 2" : null);
        InstallGrid();
        if (Settings.profileSystems) InstallProfilers();
    }

    private void InstallBenchmark()
    {
        Isolate("Tick benchmark", () => TryPatch("Tick benchmark",
            AccessTools.Method(typeof(TickManager), nameof(TickManager.DoSingleTick)),
            typeof(BenchmarkPatch), nameof(BenchmarkPatch.Prefix), nameof(BenchmarkPatch.Postfix)));
        Isolate("Pause invalidation", () => TryPatch("Pause invalidation",
            AccessTools.Method(typeof(TickManager), nameof(TickManager.TickManagerUpdate)),
            typeof(BenchmarkPatch), nameof(BenchmarkPatch.UpdatePrefix), null));
    }

    private void InstallOptimization(string label, Type type, string methodName, string prefixName, string knownConflict)
    {
        Isolate(label, () => InstallOptimizationCore(label, type, methodName, prefixName, knownConflict));
    }

    private void InstallOptimizationCore(string label, Type type, string methodName, string prefixName, string knownConflict)
    {
        if (knownConflict != null)
        {
            PatchStatus[label] = knownConflict;
            return;
        }
        MethodInfo target = AccessTools.Method(type, methodName);
        if (target == null)
        {
            PatchStatus[label] = "target missing";
            return;
        }
        var existing = Harmony.GetPatchInfo(target);
        if (existing != null && existing.Owners.Count > 0)
        {
            PatchStatus[label] = "disabled: another Harmony owner patches this method";
            return;
        }
        if (TryPatch(label, target, typeof(OptimizationPatches), prefixName, null))
            PatchSafety.Register(label, target);
    }

    private void InstallGrid()
    {
        Isolate("Grid removal", InstallGridCore);
    }

    private void InstallGridCore()
    {
        if (gridInstalled) return;
        if (!Settings.singleGridRemoval)
        {
            PatchStatus["Grid removal"] = "off";
            return;
        }
        gridTarget ??= AccessTools.Method(typeof(ThingGrid), "DeregisterInCell");
        if (gridTarget == null)
        {
            PatchStatus["Grid removal"] = "target missing";
            return;
        }
        var existing = Harmony.GetPatchInfo(gridTarget);
        if (existing != null)
            foreach (string owner in existing.Owners)
                if (owner != HarmonyId && owner != "adaptive.storage.framework" &&
                    owner != "Owlchemist.Windows.Seamless16")
                {
                    PatchStatus["Grid removal"] = "disabled: unknown Harmony owner " + owner;
                    return;
                }
        OptimizationPatches.GridTranspilerApplied = false;
        try
        {
            harmony.Patch(gridTarget, transpiler: new HarmonyMethod(
                typeof(OptimizationPatches), nameof(OptimizationPatches.DeregisterInCellTranspiler)));
            if (!OptimizationPatches.GridTranspilerApplied)
            {
                harmony.Unpatch(gridTarget, HarmonyPatchType.Transpiler, HarmonyId);
                PatchStatus["Grid removal"] = "disabled: game IL pattern not recognized";
                return;
            }
            gridInstalled = true;
            PatchStatus["Grid removal"] = "installed (preserves removal notifications)";
        }
        catch (Exception ex)
        {
            try { harmony.Unpatch(gridTarget, HarmonyPatchType.Transpiler, HarmonyId); }
            catch (Exception rollback) { Log.Warning("[Warren World Optimize] grid rollback failed: " + rollback); }
            PatchStatus["Grid removal"] = "failed: " + ex.GetType().Name;
            Log.Warning("[Warren World Optimize] grid transpiler failed: " + ex);
        }
    }

    private void UninstallGrid()
    {
        if (gridInstalled && gridTarget != null)
        {
            try { harmony.Unpatch(gridTarget, HarmonyPatchType.Transpiler, HarmonyId); }
            catch (Exception ex)
            {
                Settings.singleGridRemoval = true;
                PatchStatus["Grid removal"] = "failed to switch off";
                Log.Warning("[Warren World Optimize] grid unpatch failed: " + ex);
                return;
            }
        }
        gridInstalled = false;
        PatchStatus["Grid removal"] = "off";
    }

    private void InstallProfilers()
    {
        if (profilingTargets.Count != 0) return;
        ProfileTarget(ProfileKind.MapPreTick, typeof(Map), nameof(Map.MapPreTick));
        ProfileTarget(ProfileKind.MapPostTick, typeof(Map), nameof(Map.MapPostTick));
        ProfileTarget(ProfileKind.ThingsTick, typeof(TickList), nameof(TickList.Tick));
        ProfileTarget(ProfileKind.ThingWork, typeof(Thing), nameof(Thing.DoTick));
        ProfileTarget(ProfileKind.WorldTick, typeof(World), nameof(World.WorldTick));
        ProfileTarget(ProfileKind.WorldPawns, typeof(WorldPawns), nameof(WorldPawns.WorldPawnsTick));
        ProfileTarget(ProfileKind.PawnJobs, typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.JobTrackerTick));
        ProfileTarget(ProfileKind.WorkSearch, typeof(JobGiver_Work), nameof(JobGiver_Work.TryIssueJobPackage));
        ProfileTarget(ProfileKind.PathFinderTick, typeof(PathFinder), nameof(PathFinder.PathFinderTick));
        ProfileTarget(ProfileKind.FindPath, typeof(PathFinder), nameof(PathFinder.FindPathNow),
            new[] { typeof(IntVec3), typeof(LocalTargetInfo), typeof(Pawn), typeof(PathFinderCostTuning?), typeof(PathEndMode) });
        ProfileTarget(ProfileKind.StatValue, typeof(StatWorker), nameof(StatWorker.GetValue),
            new[] { typeof(Thing), typeof(bool), typeof(int) });
        ProfileTarget(ProfileKind.RegionDirty, typeof(RegionDirtyer), "Notify_WalkabilityChanged");
    }

    private void ProfileTarget(ProfileKind kind, Type type, string name, Type[] args = null)
    {
        Isolate("Profile " + kind, () => ProfileTargetCore(kind, type, name, args));
    }

    private void ProfileTargetCore(ProfileKind kind, Type type, string name, Type[] args)
    {
        MethodInfo method = AccessTools.Method(type, name, args);
        if (method == null)
        {
            PatchStatus["Profile " + kind] = "target missing";
            return;
        }
        if (TryPatch("Profile " + kind, method, typeof(ProfileHooks), nameof(ProfileHooks.Prefix),
            nameof(ProfileHooks.Postfix)))
        {
            ProfileStore.Register(method, kind);
            profilingTargets.Add(method);
        }
    }

    private void UninstallProfilers()
    {
        foreach (MethodInfo method in profilingTargets)
        {
            try { harmony.Unpatch(method, HarmonyPatchType.All, HarmonyId); }
            catch (Exception ex) { Log.Warning("[Warren World Optimize] profiler unpatch failed: " + ex); }
        }
        profilingTargets.Clear();
        ProfileStore.Reset();
    }

    private void Isolate(string label, Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            PatchStatus[label] = "failed: " + ex.GetType().Name;
            Log.Warning("[Warren World Optimize] " + label + " initialization failed: " + ex);
        }
    }

    private bool TryPatch(string label, MethodInfo target, Type hooks, string prefix, string postfix)
    {
        if (target == null)
        {
            PatchStatus[label] = "target missing";
            return false;
        }
        try
        {
            harmony.Patch(target,
                prefix: prefix == null ? null : new HarmonyMethod(hooks, prefix),
                postfix: postfix == null ? null : new HarmonyMethod(hooks, postfix));
            PatchStatus[label] = "installed";
            return true;
        }
        catch (Exception ex)
        {
            try { harmony.Unpatch(target, HarmonyPatchType.All, HarmonyId); }
            catch (Exception rollback) { Log.Warning("[Warren World Optimize] " + label + " rollback failed: " + rollback); }
            PatchStatus[label] = "failed: " + ex.GetType().Name;
            Log.Warning("[Warren World Optimize] " + label + " patch failed: " + ex);
            return false;
        }
    }

    public override string SettingsCategory() => "Warren World Optimize";

    public override void DoSettingsWindowContents(Rect rect)
    {
        var listing = new Listing_Standard();
        listing.Begin(rect);
        listing.Label("Experimental optimizations and sampled performance profiling.");
        listing.CheckboxLabeled("Single lookup for lister def checks", ref Settings.singleDefLookup);
        listing.Label("Lister lookup: " + Status("Lister lookup"));
        bool previouslyGridEnabled = Settings.singleGridRemoval;
        listing.CheckboxLabeled("Single scan for thing-grid removal", ref Settings.singleGridRemoval);
        if (Settings.singleGridRemoval != previouslyGridEnabled)
        {
            if (Settings.singleGridRemoval) InstallGrid();
            else UninstallGrid();
        }
        listing.Label("Grid removal: " + Status("Grid removal"));
        listing.CheckboxLabeled("Measure TPS and tick latency", ref Settings.benchmark);
        bool previouslyProfiling = Settings.profileSystems;
        listing.CheckboxLabeled("Profile systems every 32nd tick", ref Settings.profileSystems);
        if (Settings.profileSystems != previouslyProfiling)
        {
            if (Settings.profileSystems) InstallProfilers();
            else UninstallProfilers();
        }
        listing.Label(BenchmarkPatch.Summary);
        if (listing.ButtonText("Open performance dashboard"))
            Find.WindowStack.Add(new PerformanceDashboard());
        listing.End();
    }

    internal static string Status(string label) =>
        PatchStatus.TryGetValue(label, out var status) ? status : "waiting for game initialization";
}

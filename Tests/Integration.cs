using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using WarrenWorldOptimize;

var harmony = new Harmony("oddbunny.warrenworldoptimize");
var lookup = AccessTools.Method(typeof(ListerThings), nameof(ListerThings.AnyThingWithDef));
if (lookup == null) throw new Exception("Game method missing");
harmony.Patch(lookup, prefix: new HarmonyMethod(typeof(OptimizationPatches), nameof(OptimizationPatches.AnyThingWithDefPrefix)));
if (Harmony.GetPatchInfo(lookup)?.Owners.Contains(harmony.Id) != true)
    throw new Exception("Harmony patch registration failed");
typeof(OptimizeMod).GetField("Settings", BindingFlags.Static | BindingFlags.NonPublic)!
    .SetValue(null, new OptimizeSettings());
var settings = (OptimizeSettings)typeof(OptimizeMod).GetField("Settings", BindingFlags.Static | BindingFlags.NonPublic)!
    .GetValue(null)!;
settings.singleDefLookup = true;
var lister = new ListerThings(ListerThingsUse.Global);
var def = new ThingDef();
if (lister.AnyThingWithDef(def)) throw new Exception("Empty lookup should be false");
var entries = (System.Collections.Generic.Dictionary<ThingDef, System.Collections.Generic.List<Thing>>)
    typeof(ListerThings).GetField("listsByDef", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(lister)!;
entries.Add(def, new System.Collections.Generic.List<Thing>());
if (lister.AnyThingWithDef(def)) throw new Exception("Empty list should be false");
entries[def].Add(null!);
if (!lister.AnyThingWithDef(def)) throw new Exception("Nonempty list should be true");
settings.singleDefLookup = false;
if (!lister.AnyThingWithDef(def)) throw new Exception("Original path should remain available");
Console.WriteLine("Lister Harmony patch registered; optimized and original paths passed against the installed game.");

var register = typeof(PatchSafety).GetMethod("Register", BindingFlags.Static | BindingFlags.NonPublic)!;
var recheck = typeof(PatchSafety).GetMethod("Recheck", BindingFlags.Static | BindingFlags.NonPublic)!;
register.Invoke(null, new object[] { "Lister lookup", lookup });
recheck.Invoke(null, null);
if (!PatchSafety.IsSafe("Lister lookup")) throw new Exception("Own Harmony patch was treated as a conflict");
var late = new Harmony("oddbunny.warrenworldoptimize.integrationtest.late");
late.Patch(lookup, postfix: new HarmonyMethod(typeof(LatePatch), nameof(LatePatch.Postfix)));
recheck.Invoke(null, null);
if (PatchSafety.IsSafe("Lister lookup")) throw new Exception("Late Harmony owner was not detected");
settings.singleDefLookup = true;
if (!lister.AnyThingWithDef(def)) throw new Exception("Late-owner fallback did not preserve original lookup");
Console.WriteLine("Late Harmony patch detected; original method fallback passed.");

var profileTargets = new[]
{
    AccessTools.Method(typeof(Map), nameof(Map.MapPreTick)),
    AccessTools.Method(typeof(Map), nameof(Map.MapPostTick)),
    AccessTools.Method(typeof(TickList), nameof(TickList.Tick)),
    AccessTools.Method(typeof(Thing), nameof(Thing.DoTick)),
    AccessTools.Method(typeof(World), nameof(World.WorldTick)),
    AccessTools.Method(typeof(WorldPawns), nameof(WorldPawns.WorldPawnsTick)),
    AccessTools.Method(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.JobTrackerTick)),
    AccessTools.Method(typeof(JobGiver_Work), nameof(JobGiver_Work.TryIssueJobPackage)),
    AccessTools.Method(typeof(PathFinder), nameof(PathFinder.PathFinderTick)),
    AccessTools.Method(typeof(PathFinder), nameof(PathFinder.FindPathNow),
        new[] { typeof(IntVec3), typeof(LocalTargetInfo), typeof(Pawn), typeof(PathFinderCostTuning?), typeof(PathEndMode) }),
    AccessTools.Method(typeof(StatWorker), nameof(StatWorker.GetValue),
        new[] { typeof(Thing), typeof(bool), typeof(int) }),
    AccessTools.Method(typeof(RegionDirtyer), "Notify_WalkabilityChanged")
};
foreach (var profileTarget in profileTargets)
{
    if (profileTarget == null) throw new Exception("Profiler target missing");
    harmony.Patch(profileTarget,
        prefix: new HarmonyMethod(typeof(ProfileHooks), nameof(ProfileHooks.Prefix)),
        postfix: new HarmonyMethod(typeof(ProfileHooks), nameof(ProfileHooks.Postfix)));
}
Console.WriteLine($"{profileTargets.Length} profiler targets registered with Harmony.");

var dummyMethod = AccessTools.Method(typeof(ProfileDummy), nameof(ProfileDummy.Work))!;
harmony.Patch(dummyMethod,
    prefix: new HarmonyMethod(typeof(ProfileHooks), nameof(ProfileHooks.Prefix)),
    postfix: new HarmonyMethod(typeof(ProfileHooks), nameof(ProfileHooks.Postfix)));
typeof(ProfileStore).GetMethod("Register", BindingFlags.Static | BindingFlags.NonPublic)!
    .Invoke(null, new object[] { dummyMethod, ProfileKind.StatValue });
settings.profileSystems = true;
typeof(ProfileStore).GetMethod("BeginTick", BindingFlags.Static | BindingFlags.NonPublic)!
    .Invoke(null, new object[] { 32 });
var dummy = new ProfileDummy();
for (int i = 0; i < 100; i++) dummy.Work();
typeof(ProfileStore).GetMethod("EndTick", BindingFlags.Static | BindingFlags.NonPublic)!
    .Invoke(null, null);
if (!System.Linq.Enumerable.Any(ProfileStore.MethodRows(), row => row.Contains("StatValue:") && row.Contains("100 sampled calls")))
    throw new Exception("Profiler did not record patched calls");
Console.WriteLine("Sampled profiler hooks recorded patched method calls.");

public static class LatePatch
{
    public static void Postfix() { }
}

public sealed class ProfileDummy
{
    public int Value;
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public void Work() => Value++;
}

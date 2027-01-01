using System;
using System.Diagnostics;
using Verse;

namespace WarrenWorldOptimize;

public static class BenchmarkPatch
{
    internal static readonly TickWindow Window = new TickWindow(600, Stopwatch.Frequency);
    private static bool warned;

    public static string Summary => OptimizeMod.Settings == null || !OptimizeMod.Settings.benchmark
        ? "TPS benchmark: disabled."
        : Window.HasResult
            ? $"TPS {Window.Tps:F1} | tick mean {Window.MeanMs:F2} ms | P95 {Window.P95Ms:F2} ms | max {Window.MaxMs:F2} ms (last 600 ticks)"
            : $"TPS benchmark: collecting {Window.PendingTicks}/600 ticks.";

    public static void UpdatePrefix(TickManager __instance)
    {
        try
        {
            if (__instance.Paused || OptimizeMod.Settings == null || !OptimizeMod.Settings.benchmark)
                Window.Reset();
        }
        catch (Exception ex) { Warn(ex); }
    }

    public static void Prefix(TickManager __instance)
    {
        try
        {
            PatchSafety.Recheck();
            if (OptimizeMod.Settings != null && OptimizeMod.Settings.singleGridRemoval &&
                OptimizeMod.Status("Grid removal").StartsWith("installed") &&
                !OptimizationPatches.GridTranspilerApplied)
                OptimizeMod.PatchStatus["Grid removal"] = "inactive: game IL changed after patching";
            ProfileStore.BeginTick(__instance.TicksGame);
            if (OptimizeMod.Settings == null || !OptimizeMod.Settings.benchmark)
            {
                Window.Reset();
                return;
            }
            Window.Begin(Stopwatch.GetTimestamp(), __instance, __instance.TicksGame,
                Find.Maps?.Count ?? 0, __instance.CurTimeSpeed, GC.GetAllocatedBytesForCurrentThread());
        }
        catch (Exception ex) { Warn(ex); }
    }

    public static void Postfix()
    {
        try
        {
            if (OptimizeMod.Settings != null && OptimizeMod.Settings.benchmark)
                Window.End(Stopwatch.GetTimestamp(), GC.GetAllocatedBytesForCurrentThread());
            ProfileStore.EndTick();
        }
        catch (Exception ex) { Warn(ex); }
    }

    private static void Warn(Exception ex)
    {
        Window.Reset();
        ProfileStore.EndTick();
        if (OptimizeMod.Settings != null) OptimizeMod.Settings.benchmark = false;
        if (warned) return;
        warned = true;
        Log.Warning("[Warren World Optimize] tick measurement disabled after an error: " + ex);
    }
}

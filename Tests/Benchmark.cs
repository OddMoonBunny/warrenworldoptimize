using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;
using WarrenWorldOptimize;

const int iterations = 300_000;
var settings = new OptimizeSettings();
typeof(OptimizeMod).GetField("Settings", BindingFlags.Static | BindingFlags.NonPublic)!
    .SetValue(null, settings);

var lister = new ListerThings(ListerThingsUse.Global);
var defs = new ThingDef[503];
var entries = (Dictionary<ThingDef, List<Thing>>)typeof(ListerThings)
    .GetField("listsByDef", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(lister)!;
for (int i = 0; i < defs.Length; i++)
{
    defs[i] = new ThingDef { defName = "WwoBench" + i };
    defs[i].ResolveDefNameHash();
    if (i < 500) entries.Add(defs[i], new List<Thing> { null! });
}
int hits = 0;
void Lookup()
{
    for (int i = 0; i < iterations; i++)
        if (lister.AnyThingWithDef(defs[i % defs.Length])) hits++;
}

var map = (Map)RuntimeHelpers.GetUninitializedObject(typeof(Map));
map.info = new MapInfo { Size = new IntVec3(10, 1, 10) };
map.cellIndices = new CellIndices(10, 10);
var grid = new ThingGrid(map);
var cell = new IntVec3(2, 0, 2);
var things = grid.ThingsListAtFast(cell);
for (int i = 0; i < 31; i++) things.Add(new Thing { def = defs[0], thingIDNumber = i + 1 });
var target = new Thing { def = defs[0], thingIDNumber = 1000 };
things.Add(target);
var method = AccessTools.Method(typeof(ThingGrid), "DeregisterInCell")!;
var deregister = (Action<ThingGrid, Thing, IntVec3>)method.CreateDelegate(typeof(Action<ThingGrid, Thing, IntVec3>));
void GridRemoval()
{
    for (int i = 0; i < iterations; i++)
    {
        deregister(grid, target, cell);
        things.Add(target);
    }
}

static double TimeOnce(Action action)
{
    long started = Stopwatch.GetTimestamp();
    action();
    return Stopwatch.GetElapsedTime(started).TotalMilliseconds;
}

static double Median(double[] values)
{
    Array.Sort(values);
    return values[values.Length / 2];
}

for (int i = 0; i < 12; i++) { Lookup(); GridRemoval(); }
var originalLookupSamples = new double[11];
var originalGridSamples = new double[11];
for (int i = 0; i < 11; i++)
{
    originalLookupSamples[i] = TimeOnce(Lookup);
    originalGridSamples[i] = TimeOnce(GridRemoval);
}
double lookupOriginal = Median(originalLookupSamples);
double gridOriginal = Median(originalGridSamples);
var harmony = new Harmony("oddbunny.warrenworldoptimize.fullmethodbenchmark");
harmony.Patch(AccessTools.Method(typeof(ListerThings), nameof(ListerThings.AnyThingWithDef)),
    prefix: new HarmonyMethod(typeof(OptimizationPatches), nameof(OptimizationPatches.AnyThingWithDefPrefix)));
for (int i = 0; i < 12; i++)
{
    settings.singleDefLookup = false;
    Lookup();
    settings.singleDefLookup = true;
    Lookup();
}
var lookupFallbackSamples = new double[11];
var lookupOptimizedSamples = new double[11];
for (int i = 0; i < 11; i++)
{
    bool optimizedFirst = i % 2 == 0;
    for (int phase = 0; phase < 2; phase++)
    {
        bool enabled = phase == 0 ? optimizedFirst : !optimizedFirst;
        settings.singleDefLookup = enabled;
        double lookupMs = TimeOnce(Lookup);
        if (enabled)
            lookupOptimizedSamples[i] = lookupMs;
        else
            lookupFallbackSamples[i] = lookupMs;
    }
}
double lookupPatchedFallback = Median(lookupFallbackSamples);
double lookupOptimized = Median(lookupOptimizedSamples);
OptimizationPatches.GridTranspilerApplied = false;
harmony.Patch(method,
    transpiler: new HarmonyMethod(typeof(OptimizationPatches), nameof(OptimizationPatches.DeregisterInCellTranspiler)));
if (!OptimizationPatches.GridTranspilerApplied) throw new Exception("Grid transpiler did not match installed game method");
for (int i = 0; i < 12; i++) GridRemoval();
var gridOptimizedSamples = new double[11];
for (int i = 0; i < gridOptimizedSamples.Length; i++)
    gridOptimizedSamples[i] = TimeOnce(GridRemoval);
double gridOptimized = Median(gridOptimizedSamples);

Console.WriteLine("Full game methods, " + iterations.ToString("N0") + " calls, 11-trial median (ms):");
Console.WriteLine($"ListerThings.AnyThingWithDef: original {lookupOriginal:F2}, patched fallback {lookupPatchedFallback:F2}, optimized {lookupOptimized:F2}");
Console.WriteLine($"ThingGrid.DeregisterInCell: original {gridOriginal:F2}, optimized transpiler {gridOptimized:F2}");
GC.KeepAlive(hits);

using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;
using WarrenWorldOptimize;

var harmony = new Harmony("oddbunny.warrenworldoptimize.integrationtest");
var lookup = AccessTools.Method(typeof(ListerThings), nameof(ListerThings.AnyThingWithDef));
var removal = AccessTools.Method(typeof(ThingGrid), "DeregisterInCell");
if (lookup == null || removal == null) throw new Exception("Game method missing");
harmony.Patch(lookup, prefix: new HarmonyMethod(typeof(OptimizationPatches), nameof(OptimizationPatches.AnyThingWithDefPrefix)));
harmony.Patch(removal, prefix: new HarmonyMethod(typeof(OptimizationPatches), nameof(OptimizationPatches.DeregisterInCellPrefix)));
if (Harmony.GetPatchInfo(lookup)?.Owners.Contains(harmony.Id) != true ||
    Harmony.GetPatchInfo(removal)?.Owners.Contains(harmony.Id) != true)
    throw new Exception("Harmony patch registration failed");
typeof(OptimizeMod).GetField("Settings", BindingFlags.Static | BindingFlags.NonPublic)!
    .SetValue(null, new OptimizeSettings());
var settings = (OptimizeSettings)typeof(OptimizeMod).GetField("Settings", BindingFlags.Static | BindingFlags.NonPublic)!
    .GetValue(null)!;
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
var map = (Map)RuntimeHelpers.GetUninitializedObject(typeof(Map));
map.info = new MapInfo { Size = new IntVec3(10, 1, 10) };
map.cellIndices = new CellIndices(10, 10);
var grid = new ThingGrid(map);
var cell = new IntVec3(2, 0, 2);
var things = grid.ThingsListAtFast(cell);
var thing = new Thing { def = def };
things.Add(thing);
things.Add(thing);
settings.singleGridRemoval = true;
removal.Invoke(grid, new object[] { thing, cell });
if (things.Count != 1) throw new Exception("Optimized grid removal should remove one matching entry");
settings.singleGridRemoval = false;
removal.Invoke(grid, new object[] { thing, cell });
if (things.Count != 0) throw new Exception("Original grid removal should remain available");
Console.WriteLine("Both Harmony patches registered; optimized and original paths passed against the installed game.");

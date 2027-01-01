using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;
using WarrenWorldOptimize;

var method = AccessTools.Method(typeof(ThingGrid), "DeregisterInCell")!;
var deregister = (Action<ThingGrid, Thing, IntVec3>)method.CreateDelegate(typeof(Action<ThingGrid, Thing, IntVec3>));
var def = new ThingDef { defName = "WwoTranspilerTest" };
def.ResolveDefNameHash();

foreach (bool notificationFirst in new[] { true, false })
{
    var map = (Map)RuntimeHelpers.GetUninitializedObject(typeof(Map));
    map.info = new MapInfo { Size = new IntVec3(10, 1, 10) };
    map.cellIndices = new CellIndices(10, 10);
    var grid = new ThingGrid(map);
    var cell = new IntVec3(2, 0, 2);
    var list = grid.ThingsListAtFast(cell);
    var thing = new Thing { def = def, thingIDNumber = 99 };
    var adaptive = new Harmony("adaptive.storage.framework");
    var optimize = new Harmony("oddbunny.warrenworldoptimize");
    var notification = new HarmonyMethod(typeof(NotificationMock), nameof(NotificationMock.Transpiler));
    var optimized = new HarmonyMethod(typeof(OptimizationPatches), nameof(OptimizationPatches.DeregisterInCellTranspiler));
    NotificationMock.Calls = 0;
    OptimizationPatches.GridTranspilerApplied = false;
    if (notificationFirst) adaptive.Patch(method, transpiler: notification);
    optimize.Patch(method, transpiler: optimized);
    if (!notificationFirst) adaptive.Patch(method, transpiler: notification);
    if (!OptimizationPatches.GridTranspilerApplied) throw new Exception("Grid IL pattern was not optimized");

    deregister(grid, thing, cell);
    if (NotificationMock.Calls != 0) throw new Exception("Absent item triggered notification");
    list.Add(thing);
    list.Add(thing);
    deregister(grid, thing, cell);
    if (list.Count != 1 || NotificationMock.Calls != 1)
        throw new Exception("Duplicate removal or notification count changed");
    deregister(grid, thing, cell);
    if (list.Count != 0 || NotificationMock.Calls != 2)
        throw new Exception("Final removal or notification count changed");
    optimize.Unpatch(method, HarmonyPatchType.Transpiler, optimize.Id);
    list.Add(thing);
    deregister(grid, thing, cell);
    if (list.Count != 0 || NotificationMock.Calls != 3)
        throw new Exception("Switching optimization off changed Adaptive-style notification behavior");
    adaptive.Unpatch(method, HarmonyPatchType.Transpiler, adaptive.Id);
    Console.WriteLine("Grid transpiler preserved notifications with Adaptive-style patch " +
        (notificationFirst ? "before" : "after") + " optimization.");
}

public static class NotificationMock
{
    public static int Calls;

    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source)
    {
        var code = new List<CodeInstruction>(source);
        for (int i = 0; i < code.Count; i++)
        {
            if (code[i].opcode != OpCodes.Callvirt || code[i].operand is not MethodInfo method ||
                method.Name != "Remove" || method.DeclaringType != typeof(List<Thing>)) continue;
            code.InsertRange(i + 1, new[]
            {
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(NotificationMock), nameof(Notify)))
            });
            return code;
        }
        throw new Exception("Expected List.Remove call missing");
    }

    public static void Notify() => Calls++;
}

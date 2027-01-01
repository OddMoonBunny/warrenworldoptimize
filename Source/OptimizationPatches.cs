using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;

namespace WarrenWorldOptimize;

public static class OptimizationPatches
{
    public static bool GridTranspilerApplied;

    // Keep the original Remove call so other transpilers can still attach behavior to it.
    [HarmonyAfter("adaptive.storage.framework")]
    [HarmonyPriority(Priority.Last)]
    public static IEnumerable<CodeInstruction> DeregisterInCellTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        GridTranspilerApplied = false;
        var code = new List<CodeInstruction>(instructions);
        for (int i = 5; i + 8 < code.Count; i++)
        {
            if (code[i].opcode != OpCodes.Callvirt ||
                code[i].operand is not MethodInfo contains ||
                contains.Name != nameof(List<Thing>.Contains) ||
                contains.DeclaringType != typeof(List<Thing>) ||
                code[i - 5].opcode != OpCodes.Ldarg_0 ||
                code[i - 4].opcode != OpCodes.Ldfld ||
                code[i - 3].opcode != OpCodes.Ldloc_0 ||
                code[i - 2].opcode != OpCodes.Ldelem_Ref ||
                code[i - 1].opcode != OpCodes.Ldarg_1 ||
                (code[i + 1].opcode != OpCodes.Brfalse && code[i + 1].opcode != OpCodes.Brfalse_S))
                continue;
            int removeIndex = -1;
            for (int j = i + 2; j < Math.Min(code.Count, i + 12); j++)
                if (code[j].operand is MethodInfo remove && remove.Name == nameof(List<Thing>.Remove) &&
                    remove.DeclaringType == typeof(List<Thing>))
                {
                    removeIndex = j;
                    break;
                }
            if (removeIndex < 0) continue;
            int popIndex = -1;
            for (int j = removeIndex + 1; j < Math.Min(code.Count, removeIndex + 12); j++)
                if (code[j].opcode == OpCodes.Pop) { popIndex = j; break; }
            if (popIndex < 0) continue;
            for (int j = i - 5; j <= i + 1; j++)
                if (code[j].labels.Count != 0 || code[j].blocks.Count != 0)
                    return code;
            code.RemoveRange(i - 5, 7);
            removeIndex -= 7;
            popIndex -= 7;
            Label skipNotifications = generator.DefineLabel();
            code[popIndex].labels.Add(skipNotifications);
            code.InsertRange(removeIndex + 1, new[]
            {
                new CodeInstruction(OpCodes.Dup),
                new CodeInstruction(OpCodes.Brfalse, skipNotifications)
            });
            GridTranspilerApplied = true;
            return code;
        }
        return code;
    }

    public static bool AnyThingWithDefPrefix(ThingDef def, ref bool __result,
        Dictionary<ThingDef, List<Thing>> ___listsByDef)
    {
        if (!OptimizeMod.Settings.singleDefLookup || !PatchSafety.IsSafe("Lister lookup")) return true;
        __result = CoreAlgorithms.AnyInList(___listsByDef, def);
        return false;
    }

}

using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace WarrenWorldOptimize;

public static class PatchSafety
{
    private static readonly Dictionary<string, MethodInfo> targets = new Dictionary<string, MethodInfo>();
    private static readonly HashSet<string> blocked = new HashSet<string>();
    private static bool warned;

    internal static void Register(string label, MethodInfo method) => targets[label] = method;

    public static bool IsSafe(string label) => !blocked.Contains(label);

    // Once another owner touches a replacement target, leave the original path active.
    internal static void Recheck()
    {
        foreach (var pair in targets)
        {
            if (blocked.Contains(pair.Key)) continue;
            try
            {
                var patches = Harmony.GetPatchInfo(pair.Value);
                if (patches == null) continue;
                foreach (string owner in patches.Owners)
                {
                    if (owner == OptimizeMod.HarmonyId) continue;
                    blocked.Add(pair.Key);
                    OptimizeMod.PatchStatus[pair.Key] = "disabled: later Harmony patch from " + owner;
                    break;
                }
            }
            catch (System.Exception ex)
            {
                blocked.Add(pair.Key);
                OptimizeMod.PatchStatus[pair.Key] = "disabled: compatibility check failed";
                if (!warned)
                {
                    warned = true;
                    Log.Warning("[Warren World Optimize] compatibility check failed: " + ex);
                }
            }
        }
    }
}

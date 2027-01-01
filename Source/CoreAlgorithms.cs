using System.Collections.Generic;

namespace WarrenWorldOptimize;

// Kept independent of RimWorld so the exact replacement operations can be tested.
public static class CoreAlgorithms
{
    public static bool AnyInList<TKey, TValue>(Dictionary<TKey, List<TValue>> dictionary, TKey key)
    {
        return dictionary.TryGetValue(key, out List<TValue> list) && list.Count > 0;
    }

    public static void RemoveIfPresent<T>(List<T> list, T value)
    {
        list.Remove(value);
    }
}

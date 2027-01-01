using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using Verse;

namespace WarrenWorldOptimize;

public enum ProfileKind
{
    MapPreTick, MapPostTick, ThingsTick, ThingWork,
    WorldTick, WorldPawns, PawnJobs, WorkSearch, PathFinderTick,
    FindPath, StatValue, RegionDirty
}

public struct ProfileState
{
    public bool Active;
    public ProfileKind Kind;
    public int MapId;
    public long Started;
    public long Allocated;
}

public sealed class ProfileCounter
{
    public long Calls;
    public long StopwatchTicks;
    public long AllocatedBytes;
    public double Milliseconds => StopwatchTicks * 1000.0 / Stopwatch.Frequency;
}

public static class ProfileStore
{
    private static readonly Dictionary<MethodBase, ProfileKind> methods = new Dictionary<MethodBase, ProfileKind>();
    private static readonly ProfileCounter[] counters = CreateCounters();
    private static readonly Dictionary<int, ProfileCounter> mapCounters = new Dictionary<int, ProfileCounter>();
    private static object session;
    [ThreadStatic] private static bool sampledTick;

    private static ProfileCounter[] CreateCounters()
    {
        var result = new ProfileCounter[Enum.GetValues(typeof(ProfileKind)).Length];
        for (int i = 0; i < result.Length; i++) result[i] = new ProfileCounter();
        return result;
    }

    internal static void Register(MethodBase method, ProfileKind kind) => methods[method] = kind;

    internal static void BeginTick(int gameTick)
    {
        if (session != Current.Game)
        {
            Reset();
            session = Current.Game;
        }
        sampledTick = OptimizeMod.Settings != null && OptimizeMod.Settings.profileSystems && gameTick % 32 == 0;
    }

    internal static void EndTick() => sampledTick = false;

    public static void Reset()
    {
        foreach (var counter in counters)
        {
            counter.Calls = counter.StopwatchTicks = counter.AllocatedBytes = 0;
        }
        mapCounters.Clear();
        sampledTick = false;
    }

    internal static ProfileState Start(MethodBase method, object instance)
    {
        if (!sampledTick || !methods.TryGetValue(method, out ProfileKind kind)) return default;
        return new ProfileState
        {
            Active = true,
            Kind = kind,
            MapId = instance is Map map ? map.uniqueID :
                instance is Thing thing && thing.Map != null ? thing.Map.uniqueID : -1,
            Started = Stopwatch.GetTimestamp(),
            Allocated = GC.GetAllocatedBytesForCurrentThread()
        };
    }

    internal static void Finish(ProfileState state)
    {
        if (!state.Active) return;
        long duration = Stopwatch.GetTimestamp() - state.Started;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - state.Allocated;
        var counter = counters[(int)state.Kind];
        counter.Calls++;
        counter.StopwatchTicks += duration;
        counter.AllocatedBytes += bytes;
        if (state.MapId < 0 || (state.Kind != ProfileKind.MapPreTick &&
            state.Kind != ProfileKind.MapPostTick && state.Kind != ProfileKind.ThingWork)) return;
        if (!mapCounters.TryGetValue(state.MapId, out var mapCounter))
            mapCounters[state.MapId] = mapCounter = new ProfileCounter();
        mapCounter.Calls++;
        mapCounter.StopwatchTicks += duration;
        mapCounter.AllocatedBytes += bytes;
    }

    public static IEnumerable<string> MethodRows()
    {
        var order = new List<int>();
        for (int i = 0; i < counters.Length; i++) if (counters[i].Calls > 0) order.Add(i);
        order.Sort((a, b) => counters[b].StopwatchTicks.CompareTo(counters[a].StopwatchTicks));
        foreach (int i in order)
        {
            var c = counters[i];
            yield return $"{(ProfileKind)i}: {c.Milliseconds:F1} ms total / {c.Calls} sampled calls / {(c.Milliseconds / c.Calls):F3} ms per call / {c.AllocatedBytes / 1024.0:F1} KiB allocated";
        }
    }

    public static IEnumerable<string> MapRows()
    {
        foreach (var pair in mapCounters)
        {
            var c = pair.Value;
            yield return $"Map {pair.Key}: map + thing work {c.Milliseconds:F1} ms / {c.Calls} sampled calls / {c.AllocatedBytes / 1024.0:F1} KiB allocated";
        }
    }

    public static string ExportCsv()
    {
        string folder = Path.Combine(GenFilePaths.SaveDataFolderPath, "WarrenWorldOptimize");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "profile-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv");
        using var writer = new StreamWriter(path);
        writer.WriteLine("scope,name,sampled_calls,total_ms,allocated_bytes");
        for (int i = 0; i < counters.Length; i++)
        {
            var c = counters[i];
            writer.WriteLine($"method,{(ProfileKind)i},{c.Calls},{c.Milliseconds.ToString("F3", CultureInfo.InvariantCulture)},{c.AllocatedBytes}");
        }
        foreach (var pair in mapCounters)
        {
            var c = pair.Value;
            writer.WriteLine($"map,{pair.Key},{c.Calls},{c.Milliseconds.ToString("F3", CultureInfo.InvariantCulture)},{c.AllocatedBytes}");
        }
        return path;
    }
}

public static class ProfileHooks
{
    private static bool warned;

    public static void Prefix(MethodBase __originalMethod, object __instance, out ProfileState __state)
    {
        __state = default;
        try { __state = ProfileStore.Start(__originalMethod, __instance); }
        catch (Exception ex) { Warn(ex); }
    }

    public static void Postfix(ProfileState __state)
    {
        try { ProfileStore.Finish(__state); }
        catch (Exception ex) { Warn(ex); }
    }

    private static void Warn(Exception ex)
    {
        if (warned) return;
        warned = true;
        Log.Warning("[Warren World Optimize] profiler disabled after an instrumentation error: " + ex);
        if (OptimizeMod.Settings != null) OptimizeMod.Settings.profileSystems = false;
    }
}

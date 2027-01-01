using System.Diagnostics;

namespace WarrenWorldOptimize;

public static class BenchmarkPatch
{
    private static long windowStart;
    private static long tickStart;
    private static long tickTime;
    private static int ticks;
    private static double tps;
    private static double meanTickMs;

    public static string Summary => ticks == 0 && tps == 0
        ? "TPS benchmark: waiting for 600 game ticks."
        : $"TPS benchmark: {tps:F1} sustained TPS; {meanTickMs:F2} ms mean tick work (last 600 ticks).";

    public static void Prefix()
    {
        if (!OptimizeMod.Settings.benchmark) return;
        long now = Stopwatch.GetTimestamp();
        if (windowStart == 0) windowStart = now;
        tickStart = now;
    }

    public static void Postfix()
    {
        if (!OptimizeMod.Settings.benchmark)
        {
            windowStart = 0;
            tickTime = 0;
            ticks = 0;
            return;
        }
        long now = Stopwatch.GetTimestamp();
        tickTime += now - tickStart;
        if (++ticks < 600) return;
        double frequency = Stopwatch.Frequency;
        tps = ticks * frequency / (now - windowStart);
        meanTickMs = tickTime * 1000.0 / frequency / ticks;
        windowStart = now;
        tickTime = 0;
        ticks = 0;
    }
}

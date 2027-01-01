using System;

namespace WarrenWorldOptimize;

// Timing logic is independent of RimWorld so pause/load/reset behavior can be tested.
public sealed class TickWindow
{
    private readonly int size;
    private readonly long frequency;
    private readonly double[] samples;
    private long started;
    private long tickStarted;
    private long workTicks;
    private long allocatedAtStart;
    private long allocatedBytes;
    private object session;
    private object speed;
    private int mapCount;
    private int lastGameTick;
    private bool inTick;

    public int PendingTicks { get; private set; }
    public bool HasResult { get; private set; }
    public double Tps { get; private set; }
    public double MeanMs { get; private set; }
    public double P95Ms { get; private set; }
    public double MaxMs { get; private set; }
    public double AllocationBytesPerTick { get; private set; }

    public TickWindow(int size, long frequency)
    {
        this.size = size;
        this.frequency = frequency;
        samples = new double[size];
    }

    public void Reset()
    {
        started = 0;
        tickStarted = 0;
        workTicks = 0;
        allocatedAtStart = 0;
        allocatedBytes = 0;
        session = null;
        speed = null;
        PendingTicks = 0;
        HasResult = false;
        Tps = MeanMs = P95Ms = MaxMs = 0;
        AllocationBytesPerTick = 0;
        inTick = false;
    }

    public void Begin(long now, object currentSession, int gameTick, int currentMapCount, object currentSpeed, long allocated = 0)
    {
        if (session != currentSession || mapCount != currentMapCount || !Equals(speed, currentSpeed) ||
            (started != 0 && gameTick < lastGameTick))
            Reset();
        session = currentSession;
        speed = currentSpeed;
        mapCount = currentMapCount;
        lastGameTick = gameTick;
        if (started == 0) started = now;
        tickStarted = now;
        allocatedAtStart = allocated;
        inTick = true;
    }

    public void End(long now, long allocated = 0)
    {
        if (!inTick || now < tickStarted) return;
        inTick = false;
        long duration = now - tickStarted;
        samples[PendingTicks] = duration * 1000.0 / frequency;
        workTicks += duration;
        allocatedBytes += Math.Max(0, allocated - allocatedAtStart);
        if (++PendingTicks < size) return;
        long elapsed = now - started;
        if (elapsed > 0)
        {
            Tps = size * (double)frequency / elapsed;
            MeanMs = workTicks * 1000.0 / frequency / size;
            Array.Sort(samples);
            P95Ms = samples[(int)Math.Ceiling(size * 0.95) - 1];
            MaxMs = samples[size - 1];
            AllocationBytesPerTick = allocatedBytes / (double)size;
            HasResult = true;
        }
        PendingTicks = 0;
        workTicks = 0;
        allocatedBytes = 0;
        started = now;
    }
}

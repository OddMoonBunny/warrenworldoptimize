using UnityEngine;
using Verse;

namespace WarrenWorldOptimize;

public sealed class PerformanceDashboard : Window
{
    private Vector2 scroll;
    private string exportStatus;

    public override Vector2 InitialSize => new Vector2(850f, 700f);

    public PerformanceDashboard()
    {
        doCloseX = true;
        draggable = true;
        resizeable = true;
    }

    public override void DoWindowContents(Rect inRect)
    {
        Rect viewport = new Rect(0, 0, inRect.width - 18f, 1200f);
        Widgets.BeginScrollView(inRect, ref scroll, viewport);
        var listing = new Listing_Standard();
        listing.Begin(viewport);
        listing.Label("Warren World Optimize — performance dashboard");
        listing.Label(BenchmarkPatch.Summary);
        if (BenchmarkPatch.Window.HasResult)
            listing.Label($"Allocation pressure: {BenchmarkPatch.Window.AllocationBytesPerTick / 1024.0:F1} KiB per tick (simulation thread).");
        listing.GapLine();
        listing.Label("Optimization status");
        listing.Label("Lister lookup: " + OptimizeMod.Status("Lister lookup") +
            (OptimizeMod.Settings.singleDefLookup ? " | enabled" : " | switched off"));
        listing.Label("Grid removal: " + OptimizeMod.Status("Grid removal") +
            (OptimizeMod.Settings.singleGridRemoval ? " | enabled" : " | switched off"));
        listing.Label("System profiler: " + (OptimizeMod.Settings.profileSystems ? "sampling every 32nd tick" : "off"));
        listing.Label("Timing below is inclusive; nested systems may overlap.");
        listing.GapLine();
        listing.Label("Expensive methods (sampled totals)");
        foreach (string row in ProfileStore.MethodRows()) listing.Label(row);
        listing.GapLine();
        listing.Label("Map processing (MapPreTick, MapPostTick and attributed Thing.DoTick)");
        foreach (string row in ProfileStore.MapRows()) listing.Label(row);
        listing.Label("Shared TickList overhead and unspawned things are not attributed to maps.");
        if (listing.ButtonText("Clear profiling samples")) ProfileStore.Reset();
        if (listing.ButtonText("Export profiling CSV"))
        {
            try { exportStatus = "Saved " + ProfileStore.ExportCsv(); }
            catch (System.Exception ex) { exportStatus = "Export failed: " + ex.Message; }
        }
        if (!string.IsNullOrEmpty(exportStatus)) listing.Label(exportStatus);
        listing.End();
        Widgets.EndScrollView();
    }
}

# Warren World Optimize (experimental)

Standalone RimWorld 1.7.5041 Harmony mod, built against the local Waylith game assemblies. The compiled mod is in this directory: `About/About.xml` and `1.7/Assemblies/WarrenWorldOptimize.dll`.

## Optimizations

- **Single lister lookup:** `ListerThings.AnyThingWithDef` uses one dictionary lookup instead of `ContainsKey` followed by an indexer lookup.
- **Single grid removal scan:** `ThingGrid.DeregisterInCell` uses `List.Remove` directly instead of `Contains` followed by `Remove`. It preserves removal order, absent-item behavior, and the original out-of-bounds error.

Each optimization can be toggled independently in Mod Settings without restarting. Patch installation runs after startup and isolates failures by target. The lister replacement is disabled with Save Our Ship 2, and a later Harmony owner turns it off on the next game tick. The grid optimization is a transpiler that preserves the original removal call and guards notifications on successful removal. It composes with the installed Adaptive Storage Framework transpiler in either registration order and with the Windows postfix. Unknown Harmony owners on the grid method disable installation. The mod does not alter game assemblies, tick cadence, AI, or simulation rules.

These two changes remain small experimental optimizations. The lister option is off by default because full-method Harmony timings did not show a reliable gain. Full-method synthetic timings are recorded by `Tests/Benchmark.csproj`; they do not establish an improvement in loaded-game TPS. The active RimSort profile disables the lister replacement through its SOS2 compatibility guard. Whether the grid transpiler is installed is shown in the dashboard.

## Measuring

Enable **Measure TPS and tick latency** in Mod Settings and open the performance dashboard. It reports wall-clock TPS, mean/P95/maximum tick latency and simulation-thread allocation per tick over 600 ticks. Pause, speed changes, map-count changes and new game sessions invalidate the current window. Compare each optimization on and off using the same save, game speed, and camera position after a warm-up window. Use an uncapped speed for TPS comparisons; mean tick work is useful when speed is capped.

Enable **Profile systems every 32nd tick** to sample map pre/post processing, thing ticks, world pawn ticking, pawn jobs, work search, pathfinding, stat calculations and region updates. The dashboard ranks sampled methods and reports map-attributed pre/post and thing work. Timings are inclusive and nested rows overlap. Profiling is off by default because instrumentation itself has a cost. Map attribution excludes shared TickList overhead and unspawned things.

Use **Export profiling CSV** in the dashboard to save sampled method and map totals under the game's save-data folder, in `WarrenWorldOptimize/`. Profiling must be enabled during a representative loaded-save run before selecting the next replacement.

## Build and checks

```sh
dotnet build WarrenWorldOptimize.csproj
dotnet run --project Tests/Tests.csproj
dotnet run --project Tests/Integration.csproj
dotnet run --project Tests/Transpiler.csproj
dotnet run --project Tests/Benchmark.csproj
```

The integration check registers Harmony patches against the installed game, exercises lister paths, verifies late-owner fallback and confirms sampled profiler hooks. The transpiler check tests absent entries, duplicates and notification behavior with Adaptive-style patches installed before and after ours. Randomized tests compare lister behavior and test benchmark invalidation. The benchmark runs the full installed game methods with and without their optimizations; it is not a substitute for loaded-save TPS comparison.

The game source excerpts used for inspection are in `LocalDecompile/`, which is excluded from Git. RimWorld and Harmony assemblies are referenced from the local installation and are not copied into the mod.

On Linux, the build defaults to the Steam paths under your home directory. Pass `-p:RimWorldRoot=/path/to/RimWorld -p:HarmonyDll=/path/to/0Harmony.dll` to `dotnet build` if your install differs. To install or update the compiled build in RimSort's selected instance, run `python3 scripts/install_active_rimsort.py`. It copies the mod into the instance's configured local mod folder and game mod folder, adds the package to that instance's active load order if needed, and backs up the load order before changing it.

## Compatibility and scope

ILSpy inspection of the installed game covered map ticking, thing tick lists, pawn job search, work scanning, pathfinding, stat calculation, region invalidation and world pawns. The installed pathfinder already schedules Unity jobs. Separate maps are not isolated simulation domains: tick lists and world systems process shared state across maps. This build does not parallelize simulation work. Real loaded-game profiling and on/off TPS validation with the full 1.7 mod stack are still required before adding a higher-impact replacement.

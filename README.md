# Warren World Optimize (experimental)

Standalone RimWorld 1.7.5041 Harmony mod. The compiled mod is in this directory: `About/About.xml` and `1.7/Assemblies/WarrenWorldOptimize.dll`.

## Optimizations

- **Single lister lookup:** `ListerThings.AnyThingWithDef` uses one dictionary lookup instead of `ContainsKey` followed by an indexer lookup.
- **Single grid removal scan:** `ThingGrid.DeregisterInCell` uses `List.Remove` directly instead of `Contains` followed by `Remove`. It preserves removal order, absent-item behavior, and the original out-of-bounds error.

Each optimization can be toggled independently in Mod Settings without restarting. If another loaded mod has already patched a target method at initialization, this mod skips that optimization and logs the reason. The mod does not alter game assemblies, tick cadence, AI, or simulation rules.

## Measuring

Enable **Measure sustained TPS** in Mod Settings. The display reports wall-clock TPS and mean time spent doing tick work over the last 600 game ticks. Compare each optimization on and off using the same save, game speed, and camera position, after a warm-up window. Use an uncapped speed for TPS comparisons; mean tick work is useful when speed is capped. This is lightweight instrumentation, not an automated save replay.

## Build and checks

```sh
dotnet build WarrenWorldOptimize.csproj
dotnet run --project Tests/Tests.csproj
dotnet run --project Tests/Integration.csproj
dotnet run --project Tests/Benchmark.csproj
```

The integration check registers Harmony patches against the installed game and exercises both the optimized lister lookup and its original fallback. Randomized tests compare the replacement operations with the decompiled originals, including absent entries and duplicate list elements. The microbenchmark isolates operation cost; it is not a substitute for the in-game TPS comparison.

The game source excerpts used for inspection are in `LocalDecompile/`, which is excluded from Git. RimWorld and Harmony assemblies are referenced from the local installation and are not copied into the mod.

On Linux, the build defaults to the Steam paths under your home directory. Pass `-p:RimWorldRoot=/path/to/RimWorld -p:HarmonyDll=/path/to/0Harmony.dll` to `dotnet build` if your install differs. To install or update the compiled build in RimSort's selected instance, run `python3 scripts/install_active_rimsort.py`. It copies the mod into the instance's configured local mod folder and game mod folder, adds the package to that instance's active load order if needed, and backs up the load order before changing it.

## Compatibility and scope

The active 1.6 mod configuration lists Combat Extended and MultiFloors; other named mods are installed but not active in that configuration. ILSpy inspection found that Save Our Ship 2 patches `ListerThings.AnyThingWithDef` for space maps. This mod skips its lister optimization whenever SOS2 is active. The runtime guard also avoids pre-existing Harmony patches on either target, and settings show when a patch was skipped. Real loaded-game validation with the full 1.7 mod stack remains necessary. Threading was deliberately left out of this first build because these collections are mutable simulation state and require synchronized ownership and deterministic ordering.

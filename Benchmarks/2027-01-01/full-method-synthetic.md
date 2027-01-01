# Full-method synthetic benchmark

Run against the installed RimWorld 1.7.5041 assemblies on the local .NET 10 test host. Each result is the median of 11 measurements of 300,000 calls after warm-up. The grid fixture holds 31 other things plus the target, which is removed and restored each call. This measures the full Harmony-patched game method, but does not represent a loaded save or establish a TPS gain.

| Run | Grid original | Grid transpiler | Lister original | Lister patched fallback | Lister replacement |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 25.81 ms | 14.68 ms | 5.08 ms | 7.61 ms | 11.59 ms |
| 2 | 25.46 ms | 15.42 ms | 5.14 ms | 7.38 ms | 10.06 ms |

The grid transpiler reduced this fixture's method time by roughly 39–43%. The lister replacement was slower than both the original and patched fallback in these runs, so it is off by default. The grid method's share of real tick time remains unmeasured; use the in-game profiler and matching on/off saves to determine actual TPS impact.

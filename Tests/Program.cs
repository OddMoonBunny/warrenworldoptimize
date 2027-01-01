using System;
using System.Collections.Generic;
using WarrenWorldOptimize;

var random = new Random(551702);
for (int trial = 0; trial < 10000; trial++)
{
    var dictionary = new Dictionary<int, List<int>>();
    int key = random.Next(0, 20);
    for (int i = 0; i < random.Next(0, 20); i++)
        dictionary[random.Next(0, 20)] = new List<int>(new int[random.Next(0, 8)]);
    bool baseline = dictionary.ContainsKey(key) && dictionary[key].Count > 0;
    if (baseline != CoreAlgorithms.AnyInList(dictionary, key)) throw new Exception("Dictionary result differs");

}
Console.WriteLine("10,000 randomized lister equivalence checks passed.");

var session = new object();
var window = new TickWindow(3, 1000);
window.Begin(100, session, 1, 2, "Normal", 1000); window.End(110, 1100);
window.Begin(120, session, 2, 2, "Normal", 1200); window.End(130, 1300);
window.Begin(140, session, 3, 2, "Normal", 1400); window.End(150, 1500);
if (!window.HasResult || Math.Abs(window.Tps - 60) > 0.001 ||
    Math.Abs(window.MeanMs - 10) > 0.001 || window.AllocationBytesPerTick != 100)
    throw new Exception("Tick window calculation differs");
window.Reset();
if (window.HasResult || window.Tps != 0 || window.PendingTicks != 0)
    throw new Exception("Pause reset retained stale benchmark result");
window.Begin(200, session, 4, 2, "Normal"); window.End(210);
window.Begin(220, new object(), 5, 2, "Normal");
if (window.PendingTicks != 0 || window.HasResult)
    throw new Exception("New session retained partial benchmark");
window.End(230);
window.Begin(240, session, 6, 2, "Fast");
if (window.PendingTicks != 0)
    throw new Exception("Speed change retained partial benchmark");
Console.WriteLine("Tick window reset and state invalidation checks passed.");

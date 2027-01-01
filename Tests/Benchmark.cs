using System;
using System.Collections.Generic;
using System.Diagnostics;
using WarrenWorldOptimize;

const int iterations = 300000;
var dictionary = new Dictionary<int, List<int>>();
for (int i = 0; i < 500; i++) dictionary[i] = new List<int> { i };
var list = new List<int>();
for (int i = 0; i < 32; i++) list.Add(i);
int sink = 0;

static double Time(Action action)
{
    action(); // warm the JIT
    var clock = Stopwatch.StartNew();
    action();
    clock.Stop();
    return clock.Elapsed.TotalMilliseconds;
}

double lookupOriginal = Time(() =>
{
    for (int i = 0; i < iterations; i++)
    {
        int key = i % 503;
        if (dictionary.ContainsKey(key) && dictionary[key].Count > 0) sink++;
    }
});
double lookupOptimized = Time(() =>
{
    for (int i = 0; i < iterations; i++)
        if (CoreAlgorithms.AnyInList(dictionary, i % 503)) sink++;
});
double removalOriginal = Time(() =>
{
    for (int i = 0; i < iterations; i++)
    {
        if (list.Contains(31)) list.Remove(31);
        list.Add(31);
    }
});
double removalOptimized = Time(() =>
{
    for (int i = 0; i < iterations; i++)
    {
        CoreAlgorithms.RemoveIfPresent(list, 31);
        list.Add(31);
    }
});
Console.WriteLine($"Lookup, {iterations:N0} calls: original {lookupOriginal:F2} ms, optimized {lookupOptimized:F2} ms");
Console.WriteLine($"Grid-style list scan, {iterations:N0} calls: original {removalOriginal:F2} ms, optimized {removalOptimized:F2} ms");
GC.KeepAlive(sink);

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

    var original = new List<int>();
    for (int i = 0; i < random.Next(0, 15); i++) original.Add(random.Next(0, 8));
    var optimized = new List<int>(original);
    int value = random.Next(0, 8);
    if (original.Contains(value)) original.Remove(value);
    CoreAlgorithms.RemoveIfPresent(optimized, value);
    if (original.Count != optimized.Count) throw new Exception("Removal count differs");
    for (int i = 0; i < original.Count; i++)
        if (original[i] != optimized[i]) throw new Exception("Removal order differs");
}
Console.WriteLine("20,000 randomized equivalence checks passed.");

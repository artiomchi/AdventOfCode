#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using AoC.Helpers;
using System.Diagnostics;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("01.txt");
var parseTime = sw.Elapsed;

sw.Restart();
var groups = inputs
    .Select(int.Parse)
    .GroupBy(i => i)
    .Select(g => (Id: g.Key, Count: g.Count()))
    .OrderByDescending(g => g.Count)
    .ToArray();
var solveTime = sw.Elapsed;


var part1 = groups
    .Take(3)
    .Aggregate(1, (acc, g) => acc * g.Id);
var part2 = groups
    .TakeLast(3)
    .Aggregate(1, (acc, g) => acc * g.Id);


part1.DumpAndAssert("Part 1", 186276, 57062816);
part2.DumpAndAssert("Part 2", 193050, 163021374);
OutputHelpers.PrintTimings(parseTime, solveTime);

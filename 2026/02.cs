#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using AoC.Helpers;
using System.Diagnostics;

const string Colors = "roygbv";
var ColCount = Colors.Length;

var sw = Stopwatch.StartNew();
var program = FileHelpers.ReadInputText("02.txt");
var parseTime = sw.Elapsed;

sw.Reset();
var distances = Enumerable.Range(0, ColCount)
    .Select(i => Colors
        .ToDictionary(
            k => k,
            k => (Colors.IndexOf(k) - i + ColCount - 1) % ColCount + 1))
    .ToArray();
var calcTime = sw.Elapsed;

sw.Restart();
var steps1 = 0;
foreach (var ch in program)
    steps1 += distances[steps1 % ColCount][ch];
var part1Time = sw.Elapsed;
steps1.DumpAndAssert($"Part 1 ({ProgramName(program)}): ", 16, 11, 30, 35, 3930);

sw.Restart();
var steps2 = 0;
foreach (var ch in program.OrderByDescending(n => distances[0][n]))
    steps2 += distances[steps2 % ColCount][ch];
var part2Time = sw.Elapsed;
steps2.DumpAndAssert($"Part 2 ({ProgramName(program)}): ", 32, 33, 55, 103, 6433);


OutputHelpers.PrintTimings(parseTime, calcTime, part1Time, part2Time);

static string ProgramName(string program)
    => program.Length > 10 ? $"{program[..10]}..[{program.Length}]" : program;

#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using System.Diagnostics;
using AoC.Helpers;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("08.txt");
var seed = inputs[0][(inputs[0].IndexOf(':') + 2)..].Dump("Seed");
var passStart = int.Parse(inputs[1][(inputs[1].IndexOf(':') + 2)..]).Dump("Password start");
var passLength = int.Parse(inputs[2][(inputs[2].IndexOf(':') + 2)..]).Dump("Password length");
var parseTime = sw.Elapsed;

sw.Restart();
var part1 = GetPassword(seed, passStart, passLength);
var part1Time = sw.Elapsed;

sw.Restart();
var part2 = GetPassword(seed, passStart, passLength, 100000000000000);
var part2Time = sw.Elapsed;

part1.DumpAndAssert("Part 1", "dceacbed", "krbknbpwkngqpwkr");
part2.DumpAndAssert("Part 2", "edebcaac", "bgqkwkrbgqpwnkrb");

OutputHelpers.PrintTimings(parseTime, part1Time, part2Time);

static string GetPassword(string seed, int passStart, int passLength, long offset = 0)
{
    var chars = new char[passLength];
    for (long i = 0; i < passLength; i++)
        chars[i] = seed[IndexAt(seed, i + passStart + offset) - 1];
    return new string(chars);
}

static int IndexAt(string seed, long pos)
{
    if (pos < 0)
        throw new ArgumentOutOfRangeException(nameof(pos), "Position cannot be negative. Pos: " + pos);

    if (pos <= seed.Length)
        return (int)pos;

    var i = (-1 + Math.Sqrt(1 + 8 * (pos - seed.Length))) / 2;
    var step = (long)Math.Ceiling(i);
    var remainder = pos - (seed.Length + step * (step - 1) / 2);
    return IndexAt(seed, 2 * step - remainder);
}

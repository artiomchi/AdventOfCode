#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using AoC.Helpers;
using System.Diagnostics;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("04.txt");
var parseTime = sw.Elapsed;

sw.Restart();
var part1 = 0;
foreach (var code in inputs)
{
    var pattern = FindPattern(code);
    part1 += pattern.Length;
}
var part1Time = sw.Elapsed;

sw.Restart();
var fullCode = string.Join("", inputs);
var fullPattern = FindPattern(fullCode);
var part2 = fullPattern.Length;
var part2Time = sw.Elapsed;

part1.DumpAndAssert("Part 1", 16, 7956);
part2.DumpAndAssert("Part 2", 16, 1768);

OutputHelpers.PrintTimings(parseTime, part1Time, part2Time);

static string FindPattern(string code)
{
    var uniqueChars = code.Except(['?']).Distinct().Count();
    if (uniqueChars <= 1)
    {
        return "?";
    }

    walk: for (int i = uniqueChars; i < code.Length; i++)
    {
        var pattern = code[0..i];

        var pos = i;
        while (pos < code.Length)
        {
            var match = code[pos..Math.Min(pos + i, code.Length)];
            if (!CheckMatch(ref pattern, match))
                continue walk;

            pos += i;
        }

        return pattern;
    }

    return code;
}

static bool CheckMatch(ref string pattern, string match)
{
    for (int j = 0; j < match.Length; j++)
    {
        if (match[j] == '?')
            continue;

        if (pattern[j] == '?')
            pattern = pattern[..j] + match[j] + pattern[(j + 1)..];

        if (pattern[j] != match[j])
            return false;
    }
    return true;
}

#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using System.Diagnostics;
using AoC.Helpers;

char[] AllTraces = ['|', '-', 'F', '7', 'L', 'J'];

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("09.txt");
var map = Map.FromLines(inputs);
var parseTime = sw.Elapsed;

var part1 = 0L;
sw.Restart();

bool found;
do {
    found = false;
    foreach (var point in map.AllPoints())
    {
        if (map[point] != '.')
            continue;
        var validTraces = ValidTraces(map, point);
        if (validTraces.Length == 1)
        {
            map[point] = validTraces[0];
            found = true;
        }
    }
} while (found);

foreach (var point in map.AllPoints())
{
    if (map[point] is '.' or '#')
        continue;
    var traceCost = map[point] switch
    {
        '|' => 2,
        '-' => 3,
        'F' => 5,
        '7' => 7,
        'L' => 11,
        'J' => 13,
        _ => 0
    };
    part1 += (1 + point.Y + point.X * 1000) * traceCost;
}
var part1Time = sw.Elapsed;

var part2 = 0;
sw.Restart();
var part2Time = sw.Elapsed;

part1.DumpAndAssert("Part 1", 290521);
part2.DumpAndAssert("Part 2");

OutputHelpers.PrintTimings(parseTime, part1Time, part2Time);

static char[] ValidTraces(Map map, Point position)
{
    char[] AllTraces = ['|', '-', 'F', '7', 'L', 'J'];
    return AllTraces.Where(trace => IsValidTrace(map, position, trace)).ToArray();
}

static bool IsValidTrace(Map map, Point position, char trace)
{
    if (position.X == 0 && trace is '-' or '7' or 'J')
        return false;
    if (position.X == map.Width - 1 && trace is '-' or 'F' or 'L')
        return false;
    if (position.Y == 0 && trace is '|' or 'J' or 'L')
        return false;
    if (position.Y == map.Height - 1 && trace is '|' or 'F' or '7')
        return false;

    if (position.X > 0)
    {
        var left = map[position.X - 1, position.Y];
        if (left is '#' or '|' or 'J' or '7' && trace is '-' or 'J' or '7')
            return false;
        if (left is '-' or 'F' or 'L' && trace is '|' or 'F' or 'L')
            return false;
    }
    if (position.X < map.Width - 1)
    {
        var right = map[position.X + 1, position.Y];
        if (right is '#' or '|' or 'F' or 'L' && trace is '-' or 'F' or 'L')
            return false;
        if (right is '-' or 'J' or '7' && trace is '|' or 'J' or '7')
            return false;
    }
    if (position.Y > 0)
    {
        var top = map[position.X, position.Y - 1];
        if (top is '#' or '-' or 'L' or 'J' && trace is '|' or 'L' or 'J')
            return false;
        if (top is '|' or 'F' or '7' && trace is '-' or 'F' or '7')
            return false;
    }
    if (position.Y < map.Height - 1)
    {
        var bottom = map[position.X, position.Y + 1];
        if (bottom is '#' or '-' or 'F' or '7' && trace is '|' or 'F' or '7')
            return false;
        if (bottom is '|' or 'J' or 'L' && trace is '-' or 'J' or 'L')
            return false;
    }
    return true;
}

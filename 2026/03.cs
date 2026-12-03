#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using AoC.Helpers;
using System.Diagnostics;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputText("03.txt");
var map = Map.FromString(inputs);
var parseTime = sw.Elapsed;

sw.Restart();
var part1Squares = 0;
foreach (var p1 in Point.Enumerate((0, 0), (map.Width - 2, map.Height - 2)))
{
    if (map[p1] != '#')
        continue;

    var squareSize = Math.Min(map.Width - p1.X, map.Height - p1.Y);
    for (var size = 2; size <= squareSize; size++)
    {
        var p2 = new Point(p1.X + size - 1, p1.Y + size - 1);

        if (map[p1.X, p2.Y] == '#' &&
            map[p2.X, p1.Y] == '#' &&
            map[p2.X, p2.Y] == '#')
        {
            part1Squares++;
        }
    }
}
var part1Time = sw.Elapsed;

sw.Restart();
var part2Squares = 0;
foreach (var p1 in Point.Enumerate((0, 0), (map.Width - 2, map.Height - 2)))
{
    if (map[p1] != '#')
        continue;

    foreach (var p2 in Point.Enumerate((p1.X, p1.Y + 1), (map.Width - 1, map.Height - 1)))
    {
        if (map[p2] != '#')
            continue;

        var xStep = (p2.X - p1.X) / 2m;
        var yStep = (p2.Y - p1.Y) / 2m;
        if (xStep % 1 != yStep % 1)
            continue;

        (var mX, var mY) = (p1.X + xStep, p1.Y + yStep);
        var p3 = new Point((int)(mX + yStep), (int)(mY - xStep));
        var p4 = new Point((int)(mX - yStep), (int)(mY + xStep));

        if (p3.IsInBounds(map) &&
            p4.IsInBounds(map) &&
            map[p3] == '#' &&
            map[p4] == '#')
        {
            part2Squares++;
        }
    }
}
var part2Time = sw.Elapsed;

part1Squares.DumpAndAssert("Part 1", 1, 2, 5, 30, 361);
part2Squares.DumpAndAssert("Part 2", 1, 5, 6, 196, 1880);


OutputHelpers.PrintTimings(parseTime, part1Time, part2Time);

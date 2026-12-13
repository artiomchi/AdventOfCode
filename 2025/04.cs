#!/usr/bin/env dotnet
#:project ../Helpers.Visualisers/AoC.Helpers.Visualisers.csproj
using System.Diagnostics;
using AoC.Helpers;
using AoC.Helpers.Visualisers;
using Raylib_cs;

var sw = Stopwatch.StartNew();
var map = Map.FromString(FileHelpers.ReadInputText("04.txt"));
var parseTime = sw.Elapsed;

Vis.Run(
    map,
    RenderCell,
    () =>
    {
        Vis.Frame(force: true);

        sw.Restart();
        var accessible = RemoveRolls(map);
        accessible.DumpAndAssert("Part 1", 13, 1533);
        var part1Time = sw.Elapsed;

        sw.Restart();
        int totalRemoved = accessible, removed;
        while ((removed = RemoveRolls(map)) > 0)
        {
            totalRemoved += removed;
        }

        totalRemoved.DumpAndAssert("Part 2", 43, 9206);
        var part2Time = sw.Elapsed;

        OutputHelpers.PrintTimings(parseTime, part1Time, part2Time);

        for (var i = 0; i < 10 && Vis.IsOpen; i++)
        {
            FadeTrail(map);
            Vis.Frame(hold: Constants.FrameHold);
        }
    });

static void FadeTrail(Map map)
{
    foreach (var point in map.AllPoints())
    {
        if (map[point] is >= '1' and <= '9')
            map[point]--;
        else if (map[point] == '0')
            map[point] = '.';
    }
}

static int RemoveRolls(Map map)
{
    FadeTrail(map);
    foreach (var point in map.AllPoints())
    {
        if (map[point] != '@')
        {
            continue;
        }

        var adjacent = Vector.DirectionsAll.Count(direction =>
        {
            var neighbor = point + direction;
            if (!neighbor.IsInBounds(map))
            {
                return false;
            }

            return map[neighbor] is '@' or 'x';
        });

        if (adjacent < 4)
        {
            map[point] = 'x';
        }
    }

    var accessible = 0;
    foreach (var point in map.AllPoints())
    {
        if (map[point] is 'x')
        {
            accessible++;
            map[point] = '9';
        }
    }

    Vis.Frame(hold: Constants.FrameHold);
    return accessible;
}

static void RenderCell(Map map, Cell cell)
{
    var color = map[cell.Point] switch
    {
        '@' => Color.Gold,
        >= '1' and <= '9' and var trail => Raylib.ColorLerp(Color.DarkGray, Color.Green, (trail - '1') / 8f),
        _ => Color.DarkGray
    };
    cell.Fill(color);
}


static class Constants
{
    public static readonly TimeSpan FrameHold = TimeSpan.FromMilliseconds(30);
}

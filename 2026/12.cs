#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using System.Diagnostics;
using AoC.Helpers;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("12.txt");
var rooms = Room.ParseRooms(inputs).ToDictionary(r => r.Name);
var parseTime = sw.Elapsed;

sw.Restart();
foreach (var room in rooms.Values)
{
    room.SolveMundane();
}
var mapProcessTime = sw.Elapsed;

var part1 = 0L;
sw.Restart();
var part1Time = sw.Elapsed;

var part2 = 0L;
sw.Restart();
var part2Time = sw.Elapsed;

part1.DumpAndAssert("Part 1");
part2.DumpAndAssert("Part 2");

OutputHelpers.PrintTimings(parseTime, mapProcessTime, part1Time, part2Time);

partial class Room
{
    private Room(char name, Map recursiveMap, Map mundaneMap)
    {
        Name = name;
        RecursiveMap = recursiveMap;
        MundaneMap = mundaneMap;

        Left = (0, mundaneMap.Height / 2);
        Right = (mundaneMap.Width - 1, mundaneMap.Height / 2);
        Top = (mundaneMap.Height / 2, 0);
        Bottom = (mundaneMap.Height / 2, mundaneMap.Width - 1);

        Debug.Assert(mundaneMap[Left] == '.');
        Debug.Assert(mundaneMap[Right] == '.');
        Debug.Assert(mundaneMap[Top] == '.');
        Debug.Assert(mundaneMap[Bottom] == '.');
    }

    public char Name { get; }
    public Map RecursiveMap { get; }
    public Map MundaneMap { get; }
    public Point Left { get; }
    public Point Right { get; }
    public Point Top { get; }
    public Point Bottom { get; }

    public Dictionary<Direction, int> MundaneDistances { get; } = [];

    internal void SolveMundane()
    {
        void SolveFrom(Point start)
        {
            var targets = new[] { Left, Right, Top, Bottom }.Except([start]).ToArray();
            var distance = 0;
            var wave = new List<Point>([start]);
            var visited = new HashSet<Point>();
            while (wave.Count > 0)
            {
                foreach (var p in wave.Intersect(targets))
                    MundaneDistances[GetDirection(start, p)] = distance + 1;
                distance++;
                var nextWave = wave
                    .SelectMany(p => p.Neighbours(MundaneMap))
                    .Where(p => MundaneMap[p] != '#' && !visited.Contains(p))
                    .Distinct()
                    .ToList();
                foreach (var p in wave)
                    visited.Add(p);
                wave = nextWave;
            }
        }

        SolveFrom(Left);
        SolveFrom(Top);
        SolveFrom(Right);
        SolveFrom(Bottom);
    }

    private Direction GetDirection(Point from, Point to)
    {
        if ((from, to) == (Left, Top))
            return Dir.UpRight;
        if ((from, to) == (Left, Right))
            return Dir.Right;
        if ((from, to) == (Left, Bottom))
            return Dir.DownRight;
        if ((from, to) == (Top, Left))
            return Dir.DownLeft;
        if ((from, to) == (Top, Bottom))
            return Dir.Down;
        if ((from, to) == (Top, Right))
            return Dir.DownRight;
        if ((from, to) == (Right, Top))
            return Dir.UpLeft;
        if ((from, to) == (Right, Left))
            return Dir.Left;
        if ((from, to) == (Right, Bottom))
            return Dir.DownLeft;
        if ((from, to) == (Bottom, Left))
            return Dir.UpLeft;
        if ((from, to) == (Bottom, Top))
            return Dir.Up;
        if ((from, to) == (Bottom, Right))
            return Dir.UpRight;

        return Dir.None;
    }

    internal static List<Room> ParseRooms(string[] lines)
    {
        var rooms = new List<Room>();
        var i = 0;
        while (i < lines.Length)
        {
            var name = ParseName(lines[i]);
            i+=2;

            var mapEnd = i;
            while(!string.IsNullOrEmpty(lines[mapEnd]))
                mapEnd++;
            var recursiveMap = Map.FromLines(lines[i..mapEnd]);
            i = mapEnd + 1;

            mapEnd = i;
            while(lines.Length > mapEnd && !string.IsNullOrEmpty(lines[mapEnd]))
                mapEnd++;
            var mundaneMap = Map.FromLines(lines[i..mapEnd]);
            i = mapEnd + 2;

            rooms.Add(new Room(name, recursiveMap, mundaneMap));
        }

        return rooms;
    }

    [ParseFormat("Room \"{name}\":")]
    private static partial char ParseName(string line);
}
